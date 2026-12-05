using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Sirloin.Infrastructures;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.Modularity;
using Xunit;

namespace Sirloin.Platform;

public class OfflineHttpApiModule : SirloinHttpApiHostModule
{
    protected override void ConfigureRedis(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.RemoveAll<IDistributedCache>();
        context.Services.AddDistributedMemoryCache();
        context.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
    }
}

public sealed class HttpHostFixture : IAsyncLifetime
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sirloin-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _originalPublicKey = ConfigPaths.JwtPublicKeyPath;
    private readonly string _originalPrivateKey = ConfigPaths.JwtPrivateKeyPath;
    private WebApplication? _app;
    public HttpClient Client { get; private set; } = null!;
    public readonly Guid UserId = Guid.NewGuid();
    public readonly Guid AccountId = Guid.NewGuid();
    public readonly Guid SessionId = Guid.NewGuid();
    public IUserAppService UserService { get; } = Substitute.For<IUserAppService>();

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_directory);
        using var rsa = RSA.Create(2048);
        ConfigPaths.JwtPublicKeyPath = Path.Combine(_directory, "public.pem");
        ConfigPaths.JwtPrivateKeyPath = Path.Combine(_directory, "private.pem");
        await File.WriteAllTextAsync(ConfigPaths.JwtPublicKeyPath, rsa.ExportSubjectPublicKeyInfoPem());
        await File.WriteAllTextAsync(ConfigPaths.JwtPrivateKeyPath, rsa.ExportPkcs8PrivateKeyPem());

        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "Sirloin.sln"))) root = root.Parent;
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development,
            ApplicationName = typeof(SirloinHttpApiHostModule).Assembly.GetName().Name,
            ContentRootPath = Path.Combine(root!.FullName, "host", "Sirloin.HttpApi.Host")
        });
        // Clear host configuration so tests cannot pick up real cloud connection strings.
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:Issuer"] = "sirloin-tests", ["Auth:Audience"] = "sirloin-tests",
            ["ConnectionStrings:Sirloin"] = "Server=127.0.0.1;Port=1;Database=offline;User=offline;Password=offline"
        });
        builder.WebHost.UseTestServer();
        builder.Host.UseAutofac();
        await builder.AddApplicationAsync<OfflineHttpApiModule>();
        UserService.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(call => new UserDto
        {
            Id = call.Arg<Guid>(), SirloinAccountId = AccountId, DisplayName = "测试员工", StaffAccount = "ABC123456"
        });
        builder.Services.Replace(ServiceDescriptor.Singleton(UserService));
        _app = builder.Build();
        await _app.InitializeApplicationAsync();
        await _app.StartAsync();
        Client = _app.GetTestClient();
    }

    public string CreateToken(bool expired = false, bool wrongKey = false, string role = SirloinSessionConst.UserRole)
    {
        using var otherRsa = RSA.Create(2048);
        var jwt = new SessionJwtBuilder(Options.Create(new SessionJwtOptions
        {
            Issuer = "sirloin-tests", Audience = "sirloin-tests",
            PrivateKey = wrongKey ? otherRsa.ExportPkcs8PrivateKeyPem() : File.ReadAllText(ConfigPaths.JwtPrivateKeyPath)
        }));
        var now = expired ? DateTime.UtcNow.AddHours(-2) : DateTime.UtcNow;
        var session = new SirloinSession(SessionId, role) { SirloinAccountId = AccountId, CreationTime = now };
        session.UseEmailVerification("123456", "test@example.test", 10);
        session.Verify("123456", now.AddSeconds(1), 3, 60, out _);
        if (role == SirloinSessionConst.AdminRole) return jwt.CreateJwtForAdmin(session);
        return jwt.CreateJwtForUser(session, new SirloinUser(UserId, "ABC123456")
        {
            SirloinAccountId = AccountId, DisplayName = "测试员工", CreationTime = now
        });
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_app != null) await _app.DisposeAsync();
        ConfigPaths.JwtPublicKeyPath = _originalPublicKey;
        ConfigPaths.JwtPrivateKeyPath = _originalPrivateKey;
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}

public class HttpHostTests(HttpHostFixture fixture) : IClassFixture<HttpHostFixture>
{
    [Fact]
    public async Task Health_endpoint_works_without_RDS_or_Tair()
    {
        using var response = await fixture.Client.GetAsync("/health");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Sirloin");
    }

    [Fact]
    public async Task Real_user_endpoint_accepts_the_existing_token_and_user_claim()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/user-api/my/user");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.CreateToken());
        using var response = await fixture.Client.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("id").GetGuid().ShouldBe(fixture.UserId);
        await fixture.UserService.Received().GetAsync(fixture.UserId, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("expired")]
    [InlineData("wrong-key")]
    public async Task Real_user_endpoint_rejects_invalid_credentials(string kind)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/user-api/my/user");
        if (kind != "missing") request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",
            fixture.CreateToken(expired: kind == "expired", wrongKey: kind == "wrong-key"));
        using var response = await fixture.Client.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Admin_role_does_not_grant_access_to_user_role_endpoint()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/user-api/my/user");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.CreateToken(role: SirloinSessionConst.AdminRole));
        using var response = await fixture.Client.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("user-api")]
    [InlineData("admin-api")]
    public async Task Swagger_preserves_groups_bearer_security_and_polymorphic_contracts(string group)
    {
        using var response = await fixture.Client.GetAsync($"/swagger/{group}/swagger.json");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        foreach (var path in root.GetProperty("paths").EnumerateObject()) path.Name.ShouldStartWith("/" + group);
        var security = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        security.GetProperty("scheme").GetString().ShouldBe("bearer");
        root.GetProperty("security")[0].GetProperty("Bearer").ValueKind.ShouldBe(JsonValueKind.Array);
        root.GetProperty("components").GetProperty("schemas").GetProperty("Sirloin.SessionVerifyResult")
            .GetProperty("discriminator").GetProperty("propertyName").GetString().ShouldBe("success");
    }
}
