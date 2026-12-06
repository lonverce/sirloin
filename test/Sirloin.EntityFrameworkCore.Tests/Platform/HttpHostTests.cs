using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Sirloin.Accounts;
using Sirloin.EntityFrameworkCore;
using Sirloin.Infrastructures;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace Sirloin.Platform;

public class OfflineHttpApiModule : SirloinHttpApiHostModule
{
    protected override void ConfigureRedis(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.RemoveAll<IDistributedCache>();
        context.Services.AddSingleton<TestDistributedCache>();
        context.Services.AddSingleton<IDistributedCache>(provider => provider.GetRequiredService<TestDistributedCache>());
        context.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
    }
}

public sealed class HttpHostFixture : IAsyncLifetime
{
    public const string AdminEmail = "admin@example.test";
    public const string UserEmail = "user@example.test";
    public const string ManagedUserEmail = "managed-user@example.test";
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sirloin-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _originalPublicKey = ConfigPaths.JwtPublicKeyPath;
    private readonly string _originalPrivateKey = ConfigPaths.JwtPrivateKeyPath;
    private readonly string _environmentName;
    private readonly Action<IServiceCollection>? _configureServices;
    private WebApplication? _app;
    private SqliteConnection? _connection;
    public readonly DatabaseReadCounter Reads = new();
    public TestDistributedCache Cache => _app!.Services.GetRequiredService<TestDistributedCache>();
    public HttpClient Client { get; private set; } = null!;
    public readonly Guid UserId = Guid.NewGuid();
    public readonly Guid AccountId = Guid.NewGuid();
    public readonly Guid SessionId = Guid.NewGuid();
    public readonly Guid ManagedUserId = Guid.Parse("30000000-0000-0000-0000-000000000000");
    public readonly Guid ManagedAccountId = Guid.NewGuid();
    public readonly Guid OrphanUserId = Guid.Parse("20000000-0000-0000-0000-000000000000");
    public readonly Guid DisabledUserId = Guid.NewGuid();
    public DateTime LastSuccessfulLoginTime { get; } = DateTime.UtcNow.Date.AddDays(-3).AddHours(8);
    public ISessionVerifyCodeSender VerifyCodeSender { get; } = Substitute.For<ISessionVerifyCodeSender>();

    public HttpHostFixture() : this(Environments.Development) { }

    internal HttpHostFixture(string environmentName, Action<IServiceCollection>? configureServices = null)
    {
        _environmentName = environmentName;
        _configureServices = configureServices;
    }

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
            EnvironmentName = _environmentName,
            ApplicationName = typeof(SirloinHttpApiHostModule).Assembly.GetName().Name,
            ContentRootPath = Path.Combine(root!.FullName, "host", "Sirloin.HttpApi.Host")
        });
        // Clear host configuration so tests cannot pick up real cloud connection strings.
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:Issuer"] = "sirloin-tests", ["Auth:Audience"] = "sirloin-tests",
            ["Admin:EmailAddress"] = AdminEmail,
            ["ConnectionStrings:Sirloin"] = "Server=127.0.0.1;Port=1;Database=offline;User=offline;Password=offline"
        });
        builder.WebHost.UseTestServer();
        builder.Host.UseAutofac();
        await builder.AddApplicationAsync<OfflineHttpApiModule>();
        // Keep the real session repository and intercept mail so the HTTP tests need no external services.
        var connection = SirloinEntityFrameworkCoreTestModule.CreateDatabaseAndGetConnection();
        _connection = connection;
        builder.Services.Configure<AbpDbContextOptions>(options =>
            options.Configure(context => context.DbContextOptions.UseSqlite(connection).AddInterceptors(Reads)));
        builder.Services.Replace(ServiceDescriptor.Singleton(VerifyCodeSender));
        builder.Services.Replace(ServiceDescriptor.Singleton<IAbpDistributedLock, NullAbpDistributedLock>());
        _configureServices?.Invoke(builder.Services);
        _app = builder.Build();
        await _app.InitializeApplicationAsync();
        await SeedUsersAsync(_app.Services);
        await _app.StartAsync();
        Client = _app.GetTestClient();
    }

    private async Task SeedUsersAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        using var uow = provider.GetRequiredService<IUnitOfWorkManager>().Begin();
        var db = await provider.GetRequiredService<IDbContextProvider<SirloinDbContext>>().GetDbContextAsync();
        var now = DateTime.UtcNow;
        var account = new SirloinAccount(AccountId) { Name = "test-user", EmailAddress = UserEmail, CreationTime = now };
        account.Enable();
        db.Accounts.Add(account);
        db.Users.Add(new SirloinUser(UserId, "ABC123456")
        {
            SirloinAccountId = AccountId,
            DisplayName = "测试员工",
            CreationTime = now
        });

        var managedAccount = new SirloinAccount(ManagedAccountId)
        {
            Name = "managed-user", EmailAddress = ManagedUserEmail, CreationTime = now.AddDays(-1)
        };
        managedAccount.Enable();
        var disabledAccount = new SirloinAccount(Guid.NewGuid())
        {
            Name = "disabled-user", EmailAddress = "disabled-user@example.test", CreationTime = now.AddDays(-2)
        };
        db.Accounts.AddRange(managedAccount, disabledAccount);
        db.Users.AddRange(
            new SirloinUser(ManagedUserId, "ABC123457")
            {
                SirloinAccountId = ManagedAccountId, DisplayName = "受管用户", CreationTime = now.AddDays(-1)
            },
            new SirloinUser(OrphanUserId, "ABC123458")
            {
                SirloinAccountId = Guid.NewGuid(), DisplayName = "历史用户", CreationTime = now.AddDays(-1)
            },
            new SirloinUser(DisabledUserId, "ABC123459")
            {
                SirloinAccountId = disabledAccount.Id, DisplayName = "禁用用户", CreationTime = now.AddDays(-2)
            });

        // 成功会话已经过期。更晚的管理员会话、待验证会话和错误验证码均不计作普通用户登录。
        db.Sessions.AddRange(
            CreateManagedUserSession(SirloinSessionConst.UserRole, LastSuccessfulLoginTime.AddHours(-2), "123456"),
            CreateManagedUserSession(SirloinSessionConst.UserRole, LastSuccessfulLoginTime, "123456"),
            CreateManagedUserSession(SirloinSessionConst.AdminRole, LastSuccessfulLoginTime.AddHours(1), "123456"),
            CreateManagedUserSession(SirloinSessionConst.UserRole, LastSuccessfulLoginTime.AddHours(2), "654321"),
            CreateManagedUserSession(SirloinSessionConst.UserRole, LastSuccessfulLoginTime.AddHours(3)));
        var currentSession = new SirloinSession(SessionId, SirloinSessionConst.UserRole)
        {
            SirloinAccountId = AccountId,
            CreationTime = now.AddDays(-2)
        };
        currentSession.UseEmailVerification("123456", UserEmail, 10);
        db.Sessions.Add(currentSession);
        await uow.CompleteAsync();
    }

    public AsyncServiceScope CreateScope() => _app!.Services.CreateAsyncScope();

    internal TestServer Server => _app!.GetTestServer();

    private SirloinSession CreateManagedUserSession(string role, DateTime attemptTime, string? submittedCode = null)
    {
        var session = new SirloinSession(Guid.NewGuid(), role)
        {
            SirloinAccountId = ManagedAccountId,
            CreationTime = attemptTime.AddMinutes(-1)
        };
        session.UseEmailVerification("123456", ManagedUserEmail, 10);
        if (submittedCode is not null)
        {
            session.Verify(submittedCode, attemptTime, 3, 60, out _);
        }

        return session;
    }

    public string CreateToken(bool expired = false, bool wrongKey = false, string role = SirloinSessionConst.UserRole,
        Guid? userId = null, Guid? accountId = null, Guid? sessionId = null)
    {
        using var otherRsa = RSA.Create(2048);
        var jwt = new SessionJwtBuilder(Options.Create(new SessionJwtOptions
        {
            Issuer = "sirloin-tests", Audience = "sirloin-tests",
            PrivateKey = wrongKey ? otherRsa.ExportPkcs8PrivateKeyPem() : File.ReadAllText(ConfigPaths.JwtPrivateKeyPath)
        }));
        var now = expired ? DateTime.UtcNow.AddHours(-2) : DateTime.UtcNow;
        var session = new SirloinSession(sessionId ?? SessionId, role) { SirloinAccountId = accountId ?? AccountId, CreationTime = now };
        session.UseEmailVerification("123456", "test@example.test", 10);
        session.Verify("123456", now.AddSeconds(1), 3, 60, out _);
        if (role == SirloinSessionConst.AdminRole) return jwt.CreateJwtForAdmin(session);
        return jwt.CreateJwtForUser(session, new SirloinUser(userId ?? UserId, "ABC123456")
        {
            SirloinAccountId = session.SirloinAccountId, DisplayName = "测试员工", CreationTime = now
        });
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_app != null) await _app.DisposeAsync();
        if (_connection != null) await _connection.DisposeAsync();
        ConfigPaths.JwtPublicKeyPath = _originalPublicKey;
        ConfigPaths.JwtPrivateKeyPath = _originalPrivateKey;
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}

public partial class HttpHostTests(HttpHostFixture fixture) : IClassFixture<HttpHostFixture>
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
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("id").GetGuid().ShouldBe(fixture.UserId);
        body.RootElement.GetProperty("sirloinAccountId").GetGuid().ShouldBe(fixture.AccountId);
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

    [Fact]
    public async Task Admin_user_list_has_stable_pages_and_includes_disabled_and_historical_users()
    {
        using var firstResponse = await SendAdminAsync(HttpMethod.Get, "/admin-api/users");
        firstResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var first = (await firstResponse.Content.ReadFromJsonAsync<AdminUserListResultDto>()).ShouldNotBeNull();
        first.TotalCount.ShouldBe(4L);
        first.Items.Select(item => item.Id).ToArray().ShouldBe(
            [fixture.UserId, fixture.ManagedUserId, fixture.OrphanUserId, fixture.DisabledUserId]);
        first.Items[1].Account.ShouldNotBeNull().Id.ShouldBe(fixture.ManagedAccountId);
        first.Items[2].Account.ShouldBeNull();
        first.Items[3].Account.ShouldNotBeNull().Disabled.ShouldBeTrue();

        using var pageResponse = await SendAdminAsync(HttpMethod.Get, "/admin-api/users?skipCount=1&maxResultCount=2");
        pageResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = (await pageResponse.Content.ReadFromJsonAsync<AdminUserListResultDto>()).ShouldNotBeNull();
        page.TotalCount.ShouldBe(4L);
        page.Items.Select(item => item.Id).ToArray().ShouldBe([fixture.ManagedUserId, fixture.OrphanUserId]);

        using var emptyResponse = await SendAdminAsync(HttpMethod.Get, "/admin-api/users?skipCount=99");
        emptyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var empty = (await emptyResponse.Content.ReadFromJsonAsync<AdminUserListResultDto>()).ShouldNotBeNull();
        empty.TotalCount.ShouldBe(4L);
        empty.Items.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("skipCount=-1")]
    [InlineData("maxResultCount=0")]
    [InlineData("maxResultCount=101")]
    public async Task Admin_user_list_rejects_invalid_pagination(string query)
    {
        using var response = await SendAdminAsync(HttpMethod.Get, $"/admin-api/users?{query}");
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Admin_user_detail_returns_latest_successful_user_login_and_handles_missing_data()
    {
        using var response = await SendAdminAsync(HttpMethod.Get, $"/admin-api/users/{fixture.ManagedUserId}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var detail = (await response.Content.ReadFromJsonAsync<AdminUserDetailDto>()).ShouldNotBeNull();
        detail.Id.ShouldBe(fixture.ManagedUserId);
        detail.SirloinAccountId.ShouldBe(fixture.ManagedAccountId);
        detail.DisplayName.ShouldBe("受管用户");
        detail.StaffAccount.ShouldBe("ABC123457");
        detail.Account.ShouldNotBeNull().EmailAddress.ShouldBe(HttpHostFixture.ManagedUserEmail);
        detail.LastLoginTime.ShouldBe(fixture.LastSuccessfulLoginTime);

        using var neverLoggedInResponse = await SendAdminAsync(HttpMethod.Get, $"/admin-api/users/{fixture.DisabledUserId}");
        neverLoggedInResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var neverLoggedIn = (await neverLoggedInResponse.Content.ReadFromJsonAsync<AdminUserDetailDto>()).ShouldNotBeNull();
        neverLoggedIn.LastLoginTime.ShouldBeNull();

        using var orphanResponse = await SendAdminAsync(HttpMethod.Get, $"/admin-api/users/{fixture.OrphanUserId}");
        orphanResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var orphan = (await orphanResponse.Content.ReadFromJsonAsync<AdminUserDetailDto>()).ShouldNotBeNull();
        orphan.Account.ShouldBeNull();
        orphan.LastLoginTime.ShouldBeNull();

        using var missing = await SendAdminAsync(HttpMethod.Get, $"/admin-api/users/{Guid.NewGuid()}");
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Admin_can_manage_linked_account_using_id_from_user_detail()
    {
        fixture.VerifyCodeSender.ClearReceivedCalls();
        var userPath = $"/admin-api/users/{fixture.ManagedUserId}";
        using var detailResponse = await SendAdminAsync(HttpMethod.Get, userPath);
        detailResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var detail = (await detailResponse.Content.ReadFromJsonAsync<AdminUserDetailDto>()).ShouldNotBeNull();
        detail.SirloinAccountId.ShouldBe(fixture.ManagedAccountId);
        var accountPath = $"/admin-api/accounts/{detail.SirloinAccountId}";

        using var pendingResponse = await fixture.Client.PostAsJsonAsync("/user-api/sessions",
            new { emailAddress = HttpHostFixture.ManagedUserEmail });
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var pending = (await pendingResponse.Content.ReadFromJsonAsync<VerifyingSessionDto>()).ShouldNotBeNull();
        var code = fixture.VerifyCodeSender.ReceivedCalls().ShouldHaveSingleItem().GetArguments()[0].ShouldBeOfType<string>();
        var existingToken = fixture.CreateToken(userId: fixture.ManagedUserId, accountId: fixture.ManagedAccountId);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var disabled = await SendAdminAsync(HttpMethod.Post, $"{accountPath}/disable");
            disabled.StatusCode.ShouldBe(HttpStatusCode.OK);
            var account = (await disabled.Content.ReadFromJsonAsync<AccountDto>()).ShouldNotBeNull();
            account.Id.ShouldBe(fixture.ManagedAccountId);
            account.Disabled.ShouldBeTrue();
        }

        using var disabledDetailResponse = await SendAdminAsync(HttpMethod.Get, userPath);
        disabledDetailResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var disabledDetail = (await disabledDetailResponse.Content.ReadFromJsonAsync<AdminUserDetailDto>()).ShouldNotBeNull();
        disabledDetail.Account.ShouldNotBeNull().Disabled.ShouldBeTrue();

        using var requestAfterDisable = await fixture.Client.PostAsJsonAsync("/user-api/sessions",
            new { emailAddress = HttpHostFixture.ManagedUserEmail });
        requestAfterDisable.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var verifyPath = $"/user-api/sessions/{pending.Id}/verification";
        using var verifyAfterDisable = await fixture.Client.PostAsJsonAsync(verifyPath, new { verifyCode = code });
        verifyAfterDisable.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var authenticated = new HttpRequestMessage(HttpMethod.Get, "/user-api/my/user");
        authenticated.Headers.Authorization = new AuthenticationHeaderValue("Bearer", existingToken);
        using var existingJwtResponse = await fixture.Client.SendAsync(authenticated);
        existingJwtResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await existingJwtResponse.Content.ReadFromJsonAsync<UserDto>()).ShouldNotBeNull().Id.ShouldBe(fixture.ManagedUserId);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var enabled = await SendAdminAsync(HttpMethod.Post, $"{accountPath}/enable");
            enabled.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await enabled.Content.ReadFromJsonAsync<AccountDto>()).ShouldNotBeNull().Disabled.ShouldBeFalse();
        }

        using var enabledAccount = await SendAdminAsync(HttpMethod.Get, accountPath);
        enabledAccount.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await enabledAccount.Content.ReadFromJsonAsync<AccountDto>()).ShouldNotBeNull().Disabled.ShouldBeFalse();

        using var verifyAfterEnable = await fixture.Client.PostAsJsonAsync(verifyPath, new { verifyCode = code });
        verifyAfterEnable.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await verifyAfterEnable.Content.ReadFromJsonAsync<SessionVerifyResult>()).ShouldBeOfType<SessionVerifySuccessResult>();
    }

    [Fact]
    public async Task Account_disable_requires_admin_role_and_returns_not_found_for_missing_account()
    {
        using var detailResponse = await SendAdminAsync(HttpMethod.Get, $"/admin-api/users/{fixture.OrphanUserId}");
        detailResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var orphan = (await detailResponse.Content.ReadFromJsonAsync<AdminUserDetailDto>()).ShouldNotBeNull();
        orphan.Account.ShouldBeNull();
        using var missingAccount = await SendAdminAsync(HttpMethod.Post, $"/admin-api/accounts/{orphan.SirloinAccountId}/disable");
        missingAccount.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        using var anonymousList = await fixture.Client.GetAsync("/admin-api/users");
        anonymousList.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var userRequest = new HttpRequestMessage(HttpMethod.Post, $"/admin-api/accounts/{fixture.ManagedAccountId}/disable");
        userRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.CreateToken());
        using var userResponse = await fixture.Client.SendAsync(userRequest);
        userResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<HttpResponseMessage> SendAdminAsync(HttpMethod method, string path)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.CreateToken(role: SirloinSessionConst.AdminRole));
        return await fixture.Client.SendAsync(request);
    }

    [Fact]
    public async Task Admin_session_rejects_unconfigured_email_without_sending_code()
    {
        fixture.VerifyCodeSender.ClearReceivedCalls();
        using var invalidRequest = await fixture.Client.PostAsJsonAsync("/admin-api/sessions",
            new { emailAddress = "other@example.test" });
        invalidRequest.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var invalidBody = JsonDocument.Parse(await invalidRequest.Content.ReadAsStringAsync());
        invalidBody.RootElement.GetProperty("error").GetProperty("code").GetString()
            .ShouldBe(SirloinErrorCodes.InvalidAdminAccountOrPassword);
        fixture.VerifyCodeSender.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("admin-api", HttpHostFixture.AdminEmail, SirloinSessionConst.AdminRole)]
    [InlineData("user-api", HttpHostFixture.UserEmail, SirloinSessionConst.UserRole)]
    public async Task Email_code_sign_in_issues_token_for_the_session_role(string api, string email, string role)
    {
        fixture.VerifyCodeSender.ClearReceivedCalls();
        using var createResponse = await fixture.Client.PostAsJsonAsync($"/{api}/sessions",
            new { emailAddress = email.ToUpperInvariant() });
        createResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var session = (await createResponse.Content.ReadFromJsonAsync<VerifyingSessionDto>()).ShouldNotBeNull();
        session.Status.ShouldBe(SirloinSessionStatus.Verifying);
        var mailArguments = fixture.VerifyCodeSender.ReceivedCalls().ShouldHaveSingleItem().GetArguments();
        mailArguments[1].ShouldBe(email);
        var code = mailArguments[0].ShouldBeOfType<string>();

        // 填充待验证状态的缓存，再通过正常的登录入口提交会话变更。
        using var pendingRequest = new HttpRequestMessage(HttpMethod.Get, $"/{api}/my/session");
        pendingRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.CreateToken(role: role, sessionId: session.Id));
        using var pendingResponse = await fixture.Client.SendAsync(pendingRequest);
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await pendingResponse.Content.ReadFromJsonAsync<SessionDto>()).ShouldNotBeNull().Status.ShouldBe(SirloinSessionStatus.Verifying);

        using var verifyResponse = await fixture.Client.PostAsJsonAsync($"/{api}/sessions/{session.Id}/verification",
            new { verifyCode = code });
        verifyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = (await verifyResponse.Content.ReadFromJsonAsync<SessionVerifyResult>())
            .ShouldBeOfType<SessionVerifySuccessResult>();
        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        token.Claims.Single(claim => claim.Type == AbpClaimTypes.Role).Value.ShouldBe(role);

        using var sessionRequest = new HttpRequestMessage(HttpMethod.Get, $"/{api}/my/session");
        sessionRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);
        using var sessionResponse = await fixture.Client.SendAsync(sessionRequest);
        sessionResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var sessionDetail = (await sessionResponse.Content.ReadFromJsonAsync<SessionDto>()).ShouldNotBeNull();
        sessionDetail.Id.ShouldBe(session.Id);
        sessionDetail.Status.ShouldBe(SirloinSessionStatus.Verified);
    }

    [Fact]
    public async Task Swagger_admin_session_request_only_declares_email_address()
    {
        using var response = await fixture.Client.GetAsync("/swagger/admin-api/swagger.json");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");
        var request = schemas.GetProperty("Sirloin.CreateSessionByAdminRequest");
        request.GetProperty("properties").EnumerateObject().ShouldHaveSingleItem().Name.ShouldBe("emailAddress");

        var requestBody = document.RootElement.GetProperty("paths").GetProperty("/admin-api/sessions")
            .GetProperty("post").GetProperty("requestBody");
        requestBody.GetProperty("description").GetString().ShouldNotBeNull().ShouldContain("管理员邮箱");
        requestBody.GetProperty("content").EnumerateObject().Select(mediaType => mediaType.Name)
            .Order(StringComparer.Ordinal).ToArray().ShouldBe(["application/*+json", "application/json", "text/json"]);
    }

    [Fact]
    public async Task Swagger_describes_admin_user_queries_and_linked_account_workflow()
    {
        using var document = JsonDocument.Parse(await fixture.Client.GetStringAsync("/swagger/admin-api/swagger.json"));
        var root = document.RootElement;
        var paths = root.GetProperty("paths");
        var pagination = paths.GetProperty("/admin-api/users").GetProperty("get").GetProperty("parameters")
            .EnumerateArray().ToDictionary(parameter => parameter.GetProperty("name").GetString()!);
        pagination["skipCount"].GetProperty("schema").GetProperty("default").GetInt32().ShouldBe(0);
        pagination["maxResultCount"].GetProperty("schema").GetProperty("default").GetInt32().ShouldBe(20);
        pagination["skipCount"].GetProperty("schema").GetProperty("minimum").GetInt32().ShouldBe(0);
        pagination["maxResultCount"].GetProperty("schema").GetProperty("minimum").GetInt32().ShouldBe(1);
        pagination["maxResultCount"].GetProperty("schema").GetProperty("maximum").GetInt32().ShouldBe(100);

        var details = paths.GetProperty("/admin-api/users/{id}").GetProperty("get");
        details.GetProperty("responses").GetProperty("200").GetRawText()
            .ShouldContain("#/components/schemas/Sirloin.AdminUserDetailDto");
        details.GetProperty("description").GetString().ShouldNotBeNull().ShouldContain("sirloinAccountId");

        paths.TryGetProperty("/admin-api/users/{id}/status", out _).ShouldBeFalse();
        var workflow = root.GetProperty("info").GetProperty("description").GetString().ShouldNotBeNull();
        workflow.ShouldContain("sirloinAccountId");
        workflow.ShouldContain("`account` 为 `null`");
        foreach (var path in new[] { "/admin-api/accounts/{id}/disable", "/admin-api/accounts/{id}/enable" })
        {
            paths.GetProperty(path).GetProperty("post").ValueKind.ShouldBe(JsonValueKind.Object);
            workflow.ShouldContain($"POST {path}");
        }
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

    [Theory]
    [InlineData("admin-api", 9)]
    [InlineData("user-api", 11)]
    public async Task Swagger_documents_all_business_operations_and_model_fields(string group, int operationCount)
    {
        using var document = JsonDocument.Parse(await fixture.Client.GetStringAsync($"/swagger/{group}/swagger.json"));
        var root = document.RootElement;
        AssertDocumentation(root.GetProperty("info"), "description", group);
        var paths = root.GetProperty("paths").EnumerateObject().ToArray();
        paths.Sum(path => path.Value.EnumerateObject().Count()).ShouldBe(operationCount);

        foreach (var path in paths)
        {
            var anonymous = path.Name == $"/{group}/sessions" || path.Name == $"/{group}/sessions/{{id}}/verification";
            foreach (var method in path.Value.EnumerateObject())
            {
                var operation = method.Value;
                var operationName = $"{method.Name} {path.Name}";
                AssertDocumentation(operation, "summary", operationName);
                AssertDocumentation(operation, "description", operationName);

                if (operation.TryGetProperty("parameters", out var parameters))
                {
                    foreach (var parameter in parameters.EnumerateArray())
                    {
                        var name = parameter.GetProperty("name").GetString();
                        AssertDocumentation(parameter, "description", $"{operationName} parameter {name}");
                    }
                }

                // An omitted operation-level security property inherits the document-level requirements.
                var security = operation.TryGetProperty("security", out var declaredSecurity)
                    ? declaredSecurity
                    : root.GetProperty("security");
                if (anonymous)
                {
                    Assert.True(security.GetArrayLength() == 0, $"{operationName} must allow anonymous calls.");
                }
                else
                {
                    Assert.True(security.EnumerateArray().Any(requirement => requirement.TryGetProperty("Bearer", out _)),
                        $"{operationName} must advertise Bearer authentication.");
                }
            }
        }

        var schemas = root.GetProperty("components").GetProperty("schemas");
        foreach (var schema in schemas.EnumerateObject())
        {
            schema.Name.ShouldNotContain("CacheItem");
            AssertDocumentation(schema.Value, "description", schema.Name);
            if (schema.Value.TryGetProperty("properties", out var fields))
            {
                // Referenced bases are checked as separate components, including their inherited fields.
                foreach (var field in fields.EnumerateObject())
                {
                    AssertDocumentation(field.Value, "description", $"{schema.Name}.{field.Name}");
                }
            }
        }

        var verification = schemas.GetProperty("Sirloin.SessionVerifyResult");
        var variants = verification.GetProperty("discriminator").GetProperty("mapping");
        variants.GetProperty("true").GetString().ShouldEndWith("/Sirloin.SessionVerifySuccessResult");
        variants.GetProperty("false").GetString().ShouldEndWith("/Sirloin.SessionVerifyFailedResult");
        AssertDocumentation(verification.GetProperty("properties").GetProperty("success"), "description", "success");

        var successProperties = schemas.GetProperty("Sirloin.SessionVerifySuccessResult").GetProperty("allOf")
            .EnumerateArray().Single(part => part.TryGetProperty("properties", out _)).GetProperty("properties");
        foreach (var field in new[] { "session", "user", "account" })
        {
            var property = successProperties.GetProperty(field);
            Assert.False(property.TryGetProperty("nullable", out var nullable) && nullable.GetBoolean(),
                $"Successful verification must include a non-null {field}.");
        }

        var code = RequestExample(root, $"/{group}/sessions/{{id}}/verification", "post")
            .GetProperty("verifyCode").GetString();
        code.ShouldNotBeNull().Length.ShouldBe(6);
    }

    [Fact]
    public async Task Swagger_schedule_examples_match_existing_wire_contracts()
    {
        using var document = JsonDocument.Parse(await fixture.Client.GetStringAsync("/swagger/user-api/swagger.json"));
        var root = document.RootElement;
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var edits = RequestExample(root, "/user-api/arrangements/{id}", "put")
            .Deserialize<UpdateArrangementRequest>(options).ShouldNotBeNull();
        edits.MapItems[0].ShouldBeOfType<CreateMapItemDto>();
        edits.MapItems[1].ShouldBeOfType<UpdateMapItemDto>();
        edits.MapItems[2].ShouldBeOfType<DeleteMapItemDto>();
        edits.OffItems.ShouldHaveSingleItem().ShouldBeOfType<CreateOffItemDto>();

        var monthly = RequestExample(root, "/user-api/schedules", "post")
            .Deserialize<UploadWorkScheduleRequest>(options).ShouldNotBeNull();
        Validator.ValidateObject(monthly, new ValidationContext(monthly), validateAllProperties: true);
        var days = monthly.PersonalSchedules.ShouldHaveSingleItem().Items;
        days.Count.ShouldBe(DateTime.DaysInMonth(monthly.Year, monthly.Month));
        days.ShouldContain(item => item == null);
        days.ShouldContain(item => item != null && item.BaseItemId == "SHIFT-001");

        var daySchema = root.GetProperty("components").GetProperty("schemas").GetProperty("Sirloin.StaffWorkScheduleDto")
            .GetProperty("properties").GetProperty("items").GetProperty("items").GetProperty("anyOf");
        daySchema[0].GetProperty("$ref").GetString().ShouldEndWith("/Sirloin.WorkScheduleItemDto");
        daySchema[1].GetProperty("nullable").GetBoolean().ShouldBeTrue();
        daySchema[1].GetProperty("enum")[0].ValueKind.ShouldBe(JsonValueKind.Null);
    }

    private static JsonElement RequestExample(JsonElement root, string path, string method) =>
        root.GetProperty("paths").GetProperty(path).GetProperty(method)
            .GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("example");

    private static void AssertDocumentation(JsonElement target, string property, string location)
    {
        Assert.True(target.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(value.GetString()), $"Missing {property} for {location}.");
    }
}
