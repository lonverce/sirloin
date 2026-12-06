using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;

namespace Sirloin.Endpoints;

public static class SirloinApiEndpoints
{
    /// <summary>
    /// 注册 Sirloin 管理端和用户端业务端点，保留原有路径和授权范围。
    /// </summary>
    public static void MapSirloinApi(this IEndpointRouteBuilder endpoints)
    {
        var adminApi = endpoints.MapGroup("/admin-api").WithMetadata(new SirloinApiEndpointMetadata());
        var userApi = endpoints.MapGroup("/user-api").WithMetadata(new SirloinApiEndpointMetadata());

        AccountEndpoints.Map(adminApi);
        UserEndpoints.Map(adminApi);
        SessionEndpoints.Map(adminApi, userApi);
        MyEndpoints.Map(adminApi, userApi);
        ArrangementEndpoints.Map(userApi);
        WorkScheduleEndpoints.Map(userApi);

        ((IEndpointConventionBuilder)adminApi).Finally(DeferContentTypeValidation);
        ((IEndpointConventionBuilder)userApi).Finally(DeferContentTypeValidation);
    }

    /// <summary>
    /// 在业务端点执行前接入原有 JSON 请求格式和 ABP 错误响应兼容处理。
    /// </summary>
    public static IApplicationBuilder UseSirloinApiCompatibility(this IApplicationBuilder app) =>
        app.UseMiddleware<SirloinApiMiddleware>();

    private static void DeferContentTypeValidation(EndpointBuilder endpoint)
    {
        // 让 JSON 绑定在授权之后校验媒体类型，避免路由阶段直接返回 415，覆盖原有的 401 或 403。
        for (var index = endpoint.Metadata.Count - 1; index >= 0; index--)
        {
            if (endpoint.Metadata[index] is IAcceptsMetadata)
            {
                endpoint.Metadata.RemoveAt(index);
            }
        }
    }
}

internal sealed class SirloinApiEndpointMetadata;
