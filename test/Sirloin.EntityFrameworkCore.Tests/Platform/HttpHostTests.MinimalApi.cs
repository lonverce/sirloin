using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Shouldly;
using Sirloin.Arrangements;
using Sirloin.Sessions;
using Xunit;

namespace Sirloin.Platform;

public partial class HttpHostTests
{
    [Fact]
    public async Task Sirloin_routes_are_mapped_once_as_minimal_endpoints()
    {
        await using var scope = fixture.CreateScope();
        var routes = scope.ServiceProvider.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToArray();
        var business = routes.Where(endpoint =>
        {
            var pattern = endpoint.RoutePattern.RawText?.TrimStart('/');
            return pattern?.StartsWith("admin-api/", StringComparison.Ordinal) == true ||
                pattern?.StartsWith("user-api/", StringComparison.Ordinal) == true;
        }).ToArray();

        foreach (var endpoint in business)
        {
            endpoint.Metadata.GetMetadata<ControllerActionDescriptor>().ShouldBeNull();
        }

        var operations = business.SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
            .Select(method => $"{method} {endpoint.RoutePattern.RawText!.Trim('/')}"));
        string[] expected =
        [
            "GET admin-api/accounts/{id}", "POST admin-api/accounts/{id}/disable", "POST admin-api/accounts/{id}/enable",
            "GET admin-api/users", "POST admin-api/users", "GET admin-api/users/{id}", "GET admin-api/my/session",
            "POST admin-api/sessions", "POST admin-api/sessions/{id}/verification",
            "GET user-api/my/session", "GET user-api/my/user", "GET user-api/my/account",
            "POST user-api/sessions", "POST user-api/sessions/{id}/verification", "POST user-api/schedules",
            "GET user-api/arrangements", "GET user-api/arrangements/{id:guid}", "PUT user-api/arrangements/{id:guid}",
            "DELETE user-api/arrangements/{id:guid}", "POST user-api/arrangements/reload"
        ];
        operations.Order(StringComparer.Ordinal).ToArray().ShouldBe(expected.Order(StringComparer.Ordinal).ToArray());
        routes.Single(endpoint => endpoint.RoutePattern.RawText?.Trim('/') == "health")
            .Metadata.GetMetadata<ControllerActionDescriptor>().ShouldBeNull();

        foreach (var group in new[] { "admin-api", "user-api" })
        {
            using var document = JsonDocument.Parse(await fixture.Client.GetStringAsync($"/swagger/{group}/swagger.json"));
            var documented = document.RootElement.GetProperty("paths").EnumerateObject()
                .SelectMany(path => path.Value.EnumerateObject()
                    .Select(method => $"{method.Name.ToUpperInvariant()} {path.Name.TrimStart('/')}"));
            documented.Order(StringComparer.Ordinal).ToArray().ShouldBe(expected
                .Where(operation => operation.Contains($" {group}/", StringComparison.Ordinal))
                .Select(operation => operation.Replace("{id:guid}", "{id}", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal).ToArray());
        }
    }

    [Fact]
    public async Task LocalAdmin_authentication_keeps_its_existing_endpoint_scope()
    {
        async Task<int> GetOnLoopbackAsync(string path)
        {
            var response = await fixture.Server.SendAsync(context =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Loopback;
                context.Request.Method = HttpMethods.Get;
                context.Request.Path = path;
            });
            return response.Response.StatusCode;
        }

        (await GetOnLoopbackAsync($"/admin-api/accounts/{fixture.AccountId}")).ShouldBe(StatusCodes.Status200OK);
        (await GetOnLoopbackAsync("/admin-api/users")).ShouldBe(StatusCodes.Status200OK);
        (await GetOnLoopbackAsync("/admin-api/my/session")).ShouldBe(StatusCodes.Status401Unauthorized);
        (await GetOnLoopbackAsync("/user-api/my/user")).ShouldBe(StatusCodes.Status401Unauthorized);
    }

    [Theory]
    [InlineData("user-api", SirloinSessionConst.AdminRole)]
    [InlineData("admin-api", SirloinSessionConst.UserRole)]
    public async Task Both_current_session_routes_accept_the_callers_bearer_session(string api, string role)
    {
        using var response = await SendUserAsync(HttpMethod.Get, $"/{api}/my/session", fixture.CreateToken(role: role));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<SessionDto>()).ShouldNotBeNull().Id.ShouldBe(fixture.SessionId);
    }

    [Theory]
    [InlineData("/admin-api/accounts/invalid", "id")]
    [InlineData("/admin-api/users/invalid", "id")]
    [InlineData("/admin-api/users?skipCount=no", "skipCount")]
    [InlineData("/admin-api/users?maxResultCount=101", "maxResultCount")]
    public async Task Invalid_route_and_query_values_return_abp_field_errors(string path, string member)
    {
        using var response = await SendAdminAsync(HttpMethod.Get, path);
        await AssertValidationMemberAsync(response, member);
    }

    [Theory]
    [InlineData("{", "$")]
    [InlineData("{\"emailAddress\":null}", "$.emailAddress")]
    [InlineData("{\"emailAddress\":\"invalid\"}", "emailAddress")]
    public async Task Json_binding_and_dto_validation_return_abp_field_errors(string body, string member)
    {
        using var response = await fixture.Client.PostAsync("/admin-api/sessions", new StringContent(body, Encoding.UTF8, "application/json"));
        await AssertValidationMemberAsync(response, member);
    }

    [Theory]
    [InlineData("application/json")]
    [InlineData("text/json")]
    [InlineData("application/vnd.sirloin+json")]
    public async Task Existing_json_request_media_types_reach_the_application_service(string mediaType)
    {
        using var response = await fixture.Client.PostAsync("/admin-api/sessions",
            new StringContent("""{"emailAddress":"unconfigured@example.test"}""", Encoding.UTF8, mediaType));
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("error").GetProperty("code").GetString()
            .ShouldBe(SirloinErrorCodes.InvalidAdminAccountOrPassword);
    }

    [Fact]
    public async Task Unsupported_media_and_unmatched_route_keep_the_original_status_codes()
    {
        using var wrongMedia = await fixture.Client.PostAsync("/admin-api/sessions", new StringContent("{}", Encoding.UTF8, "text/plain"));
        wrongMedia.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
        (await wrongMedia.Content.ReadAsStringAsync()).ShouldBeEmpty();

        using var invalidId = await SendUserAsync(HttpMethod.Get, "/user-api/arrangements/invalid");
        invalidId.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Authorization_precedes_request_binding_on_protected_endpoints()
    {
        using var anonymous = await fixture.Client.PostAsync("/admin-api/users", new StringContent("{}", Encoding.UTF8, "text/plain"));
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var user = await SendUserAsync(HttpMethod.Post, "/admin-api/users", content: new StringContent("{}", Encoding.UTF8, "text/plain"));
        user.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var admin = await SendUserAsync(HttpMethod.Post, "/admin-api/users", fixture.CreateToken(role: SirloinSessionConst.AdminRole),
            new StringContent("{}", Encoding.UTF8, "text/plain"));
        admin.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task Browser_cookie_requests_still_require_an_antiforgery_token()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/admin-api/sessions")
        {
            Content = JsonContent.Create(new { emailAddress = "unconfigured@example.test" })
        };
        request.Headers.Add("Cookie", "XSRF-TOKEN=example");
        using var response = await fixture.Client.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_failed_arrangement_update_does_not_commit_earlier_items()
    {
        var arrangement = await SeedCacheArrangementAsync();
        var path = $"/user-api/arrangements/{arrangement.Id}";
        var shiftId = arrangement.BaseItems.Single().Id;
        using var response = await SendUserAsync(HttpMethod.Put, path, content: JsonContent.Create(new UpdateArrangementRequest
        {
            MapItems =
            [
                new CreateMapItemDto { Name = "新班次", BaseItemId = shiftId },
                new CreateMapItemDto { Name = "A", BaseItemId = shiftId }
            ],
            OffItems = []
        }));
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("error").GetProperty("code").GetString().ShouldBe(SirloinErrorCodes.MapItemNameConflict);

        await WithDatabaseAsync(async db =>
            (await db.Set<MapItem>().CountAsync(item => item.ArrangementId == arrangement.Id)).ShouldBe(1));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Home")]
    [InlineData("/Home/Index/example")]
    public async Task Development_home_preserves_the_existing_paths_and_redirects_to_swagger(string path)
    {
        using var response = await fixture.Client.GetAsync(path);
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location?.OriginalString.ShouldBe("/swagger");
    }

    [Fact]
    public async Task Health_keeps_its_json_representation_and_abp_keeps_its_swagger_routes()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Accept.ParseAdd("application/json");
        using var health = await fixture.Client.SendAsync(request);
        health.StatusCode.ShouldBe(HttpStatusCode.OK);
        health.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
        (await health.Content.ReadFromJsonAsync<string>()).ShouldBe("Sirloin");

        using var swagger = await fixture.Client.GetAsync("/swagger/index.html");
        swagger.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var cookie = await fixture.Client.GetAsync("/Abp/Swashbuckle/SetCsrfCookie");
        cookie.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Production_home_reload_and_upload_use_the_existing_contracts()
    {
        var schedules = Substitute.For<IWorkScheduleAppService>();
        schedules.UploadAsync(Arg.Any<UploadWorkScheduleRequest>(), Arg.Any<CancellationToken>())
            .Returns(new UploadWorkScheduleResponse { UseStaffAccount = "ABC123456", StoreName = "测试门店", SaveCount = 1 });
        var arrangements = Substitute.For<IArrangementAppService>();
        var production = new HttpHostFixture(Environments.Production, services =>
        {
            services.Replace(ServiceDescriptor.Singleton(schedules));
            services.Replace(ServiceDescriptor.Singleton(arrangements));
        });

        try
        {
            await production.InitializeAsync();
            using var home = await production.Client.GetAsync("/");
            home.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await home.Content.ReadAsStringAsync()).ShouldBe("Sirloin");

            var token = new AuthenticationHeaderValue("Bearer", production.CreateToken());
            using var reload = new HttpRequestMessage(HttpMethod.Post, "/user-api/arrangements/reload");
            reload.Headers.Authorization = token;
            using var reloaded = await production.Client.SendAsync(reload);
            reloaded.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            (await reloaded.Content.ReadAsStringAsync()).ShouldBeEmpty();
            await arrangements.Received(1).ReloadAsync(Arg.Any<CancellationToken>());

            var items = new WorkScheduleItemDto?[29];
            items[0] = new WorkScheduleItemDto { BaseItemId = "SHIFT-001", PreOt = 1 };
            using var upload = new HttpRequestMessage(HttpMethod.Post, "/user-api/schedules")
            {
                Content = JsonContent.Create(new UploadWorkScheduleRequest
                {
                    Year = 2028, Month = 2, StoreId = "STORE-001", Brand = "BRAND",
                    PersonalSchedules = [new StaffWorkScheduleDto { StaffId = "ABC123456", StaffName = "测试员工", Items = items.ToList() }]
                })
            };
            upload.Headers.Authorization = token;
            using var uploaded = await production.Client.SendAsync(upload);
            uploaded.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await uploaded.Content.ReadFromJsonAsync<UploadWorkScheduleResponse>()).ShouldNotBeNull().SaveCount.ShouldBe(1);
            await schedules.Received(1).UploadAsync(Arg.Is<UploadWorkScheduleRequest>(request =>
                request.PersonalSchedules[0].Items.Count == 29 &&
                request.PersonalSchedules[0].Items[0]!.BaseItemId == "SHIFT-001" &&
                request.PersonalSchedules[0].Items[1] == null), Arg.Any<CancellationToken>());
        }
        finally
        {
            await production.DisposeAsync();
        }
    }

    private static async Task AssertValidationMemberAsync(HttpResponseMessage response, string member)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("error").GetProperty("validationErrors").EnumerateArray()
            .SelectMany(error => error.GetProperty("members").EnumerateArray())
            .Select(value => value.GetString()).ShouldContain(member);
    }
}
