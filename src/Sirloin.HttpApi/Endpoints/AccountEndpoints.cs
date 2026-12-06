using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Sirloin.Sessions;

namespace Sirloin.Endpoints;

internal static class AccountEndpoints
{
    internal static void Map(RouteGroupBuilder adminApi)
    {
        var accounts = adminApi.MapGroup("/accounts").WithTags("Account")
            .RequireAuthorization(new AuthorizeAttribute
            {
                Roles = SirloinSessionConst.AdminRole,
                AuthenticationSchemes = "LocalAdmin,Bearer"
            });

        accounts.MapGet("/{id}", GetAsync);
        accounts.MapPost("/{id}/disable", DisableAsync);
        accounts.MapPost("/{id}/enable", EnableAsync);
    }

    /// <summary>
    /// 查询指定登录账户。
    /// </summary>
    /// <remarks>
    /// 前端使用 Admin 角色的 Bearer JWT。用管理端用户详情返回的 sirloinAccountId 查询登录账户，响应包含邮箱和是否禁用。
    /// </remarks>
    /// <param name="id">站内登录账户 GUID，取用户资料的 sirloinAccountId。</param>
    /// <param name="appService">账户应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回指定账户。</response>
    /// <response code="401">缺少有效认证。</response>
    /// <response code="403">当前身份不具备管理员权限。</response>
    /// <response code="404">账户不存在。</response>
    private static async Task<AccountDto> GetAsync(
        [FromServices] IAccountAppService appService,
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        return await appService.GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// 禁用指定登录账户。
    /// </summary>
    /// <remarks>
    /// 前端使用 Admin 角色的 Bearer JWT。操作保存并返回账户的禁用状态。禁用后普通账户不能再申请邮箱验证码或通过验证码取得新令牌；此接口不会主动撤销已经签发的 JWT。重复禁用仍返回当前状态。
    /// </remarks>
    /// <param name="id">要禁用的站内登录账户 GUID，取用户资料的 sirloinAccountId。</param>
    /// <param name="appService">账户应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回禁用后的账户，disabled 为 true。</response>
    /// <response code="401">缺少有效认证。</response>
    /// <response code="403">当前身份不具备管理员权限。</response>
    /// <response code="404">账户不存在。</response>
    private static async Task<AccountDto> DisableAsync(
        [FromServices] IAccountAppService appService,
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        return await appService.DisableAsync(id, cancellationToken);
    }

    /// <summary>
    /// 重新启用指定登录账户。
    /// </summary>
    /// <remarks>
    /// 前端使用 Admin 角色的 Bearer JWT。操作保存并返回账户状态；已启用的普通账户可重新按邮箱验证码流程登录。重复启用仍返回当前状态。
    /// </remarks>
    /// <param name="id">要启用的站内登录账户 GUID，取用户资料的 sirloinAccountId。</param>
    /// <param name="appService">账户应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回启用后的账户，disabled 为 false。</response>
    /// <response code="401">缺少有效认证。</response>
    /// <response code="403">当前身份不具备管理员权限。</response>
    /// <response code="404">账户不存在。</response>
    private static async Task<AccountDto> EnableAsync(
        [FromServices] IAccountAppService appService,
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        return await appService.EnableAsync(id, cancellationToken);
    }
}
