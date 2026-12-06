using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Sirloin.Sessions;

namespace Sirloin.Endpoints;

internal static class ArrangementEndpoints
{
    internal static void Map(RouteGroupBuilder userApi)
    {
        var arrangements = userApi.MapGroup("/arrangements").WithTags("Arrangement")
            .RequireAuthorization(new AuthorizeAttribute { Roles = SirloinSessionConst.UserRole });

        arrangements.MapGet("", GetAllAsync);
        arrangements.MapGet("/{id:guid}", GetAsync);
        arrangements.MapPut("/{id:guid}", UpdateAsync);
        arrangements.MapDelete("/{id:guid}", DeleteAsync);
        arrangements.MapPost("/reload", ReloadAsync);
    }

    /// <summary>
    /// 列出当前用户的门店排班配置。
    /// </summary>
    /// <remarks>
    /// 需要 User 角色的 Bearer JWT。结果按创建时间倒序。列表可包含已禁用的配置，前端应查看 disabled。使用列表项的 id 查询配置详情。首次使用或门店信息过期时先调用 reload。
    /// </remarks>
    /// <param name="appService">排班配置应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回当前用户的配置列表。没有可见配置时返回空数组。</response>
    /// <response code="401">缺少有效 JWT。</response>
    /// <response code="403">令牌角色不是 User。</response>
    private static async Task<List<ArrangementListDto>> GetAllAsync(
        [FromServices] IArrangementAppService appService,
        CancellationToken cancellationToken = default)
    {
        return await appService.GetAllAsync(cancellationToken);
    }

    /// <summary>
    /// 查看某个门店的排班配置详情。
    /// </summary>
    /// <remarks>
    /// 需要 User 角色的 Bearer JWT。详情包含基本班次、自定义班次映射、休假映射和门店员工名单。配置映射时使用站内基本班次 id；生成上传请求时使用该班次的 externalId。
    /// </remarks>
    /// <param name="id">站内排班配置 GUID，取自配置列表的 id。</param>
    /// <param name="appService">排班配置应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回指定门店的排班配置及其列表数据。</response>
    /// <response code="401">缺少有效 JWT。</response>
    /// <response code="403">令牌角色不是 User。</response>
    /// <response code="404">该用户范围内找不到指定配置。</response>
    private static async Task<ArrangementDto> GetAsync(
        [FromServices] IArrangementAppService appService, Guid id,
        CancellationToken cancellationToken = default)
    {
        return await appService.GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// 按操作列表更新班次和休假映射。
    /// </summary>
    /// <remarks>
    /// 需要 User 角色的 Bearer JWT。先按顺序应用 mapItems，再应用 offItems。数组中的每项通过 $type 指定动作，未列出的映射保留。班次映射可创建、更新和删除，休假映射可创建和删除。查询详情获取站内班次和映射 ID 之后再提交。遇到 SE:BaseItemNotFound 或 SE:MapItemNotFound 时重新获取配置详情。遇到 SE:MapItemNameConflict、SE:OffItemNameConflict 或 SE:AutoAddItemNameContainsAdd 时修正名称再提交。
    /// </remarks>
    /// <param name="id">要修改的站内排班配置 GUID，取配置列表或详情的 id。</param>
    /// <param name="request">包含两个增量操作列表，没有改动的部分传空数组。映射引用同一配置下的班次和映射。</param>
    /// <param name="appService">排班配置应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回修改后的完整配置详情，用于刷新前端。</response>
    /// <response code="400">字段、操作类型或判别值无效。</response>
    /// <response code="401">缺少有效 JWT。</response>
    /// <response code="403">角色不匹配，或班次/映射不存在、名称冲突、自动加班代码含加号。</response>
    /// <response code="404">该用户范围内找不到指定配置。</response>
    private static async Task<ArrangementDto> UpdateAsync(
        [FromServices] IArrangementAppService appService, Guid id,
        [FromBody] UpdateArrangementRequest request,
        CancellationToken cancellationToken = default)
    {
        return await appService.UpdateAsync(id, request, cancellationToken);
    }

    /// <summary>
    /// 删除当前用户的一条站内排班配置。
    /// </summary>
    /// <remarks>
    /// 需要 User 角色的 Bearer JWT。此操作只删除 Sirloin 中的配置及其本地映射；目标在当前用户范围内不存在时直接完成。若门店仍在中智可用，同步时可重新创建默认配置。
    /// </remarks>
    /// <param name="id">要删除的站内配置 GUID，取门店配置列表的 id。</param>
    /// <param name="appService">排班配置应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="204">请求处理完成，无响应体。</response>
    /// <response code="401">缺少有效 JWT。</response>
    /// <response code="403">令牌角色不是 User。</response>
    private static async Task<NoContent> DeleteAsync(
        [FromServices] IArrangementAppService appService, Guid id,
        CancellationToken cancellationToken = default)
    {
        await appService.DeleteAsync(id, cancellationToken);
        return TypedResults.NoContent();
    }

    /// <summary>
    /// 从中智同步当前用户的门店排班配置。
    /// </summary>
    /// <remarks>
    /// 需要 User 角色的 Bearer JWT。按当前用户绑定的员工账号同步门店、员工名单和基本班次，新增或更新站内配置；不再属于同步范围的配置会标为禁用，被移除的基本班次及对应映射会清理。成功后重新读取列表或详情。此操作不会提交月排班。
    /// </remarks>
    /// <param name="appService">排班配置应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="204">同步完成，无响应体。</response>
    /// <response code="401">缺少有效 JWT。</response>
    /// <response code="403">令牌角色不是 User。</response>
    private static async Task<NoContent> ReloadAsync(
        [FromServices] IArrangementAppService appService,
        CancellationToken cancellationToken = default)
    {
        await appService.ReloadAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
