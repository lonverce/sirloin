using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Sirloin.Sessions;
using Volo.Abp.Users;

namespace Sirloin.Endpoints;

internal static class MyEndpoints
{
    internal static void Map(RouteGroupBuilder adminApi, RouteGroupBuilder userApi)
    {
        adminApi.MapGet("/my/session", GetCurrentSessionAsync).WithTags("My").RequireAuthorization();

        var my = userApi.MapGroup("/my").WithTags("My").RequireAuthorization();
        my.MapGet("/session", GetCurrentSessionAsync);
        my.MapGet("/user", GetUserAsync).RequireAuthorization(new AuthorizeAttribute { Roles = SirloinSessionConst.UserRole });
        my.MapGet("/account", GetAccountAsync).RequireAuthorization(new AuthorizeAttribute { Roles = SirloinSessionConst.UserRole });
    }

    /// <summary>
    /// 查询当前 JWT 对应的会话。
    /// </summary>
    /// <remarks>
    /// 使用有效的 Bearer JWT。管理端和用户端路径均读取该令牌的会话声明，只返回调用者自己的会话。响应可用于确认角色和当前会话的到期时间。
    /// </remarks>
    /// <param name="sessionAppService">由服务端注入的会话服务。</param>
    /// <param name="currentUser">由服务端从认证上下文读取的当前用户。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回当前登录会话的状态、角色及到期时间。</response>
    /// <response code="401">缺少有效 JWT，或令牌已过期。</response>
    /// <response code="404">令牌所关联的会话记录不存在。</response>
    private static async Task<SessionDto> GetCurrentSessionAsync(
        [FromServices] ISessionAppService sessionAppService,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken = default)
    {
        return await sessionAppService.GetAsync(Guid.Parse(currentUser.GetSessionId()), cancellationToken);
    }

    /// <summary>
    /// 查询当前普通用户资料。
    /// </summary>
    /// <remarks>
    /// 需要 User 角色的 Bearer JWT。服务端从令牌读取站内用户 ID，无需额外传参。返回的中智员工账号用于门店同步与排班提交。
    /// </remarks>
    /// <param name="userAppService">由服务端注入的用户服务。</param>
    /// <param name="currentUser">由服务端从认证上下文读取的当前用户。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回当前用户的昵称、账户关联及中智员工账号。</response>
    /// <response code="401">缺少有效 JWT。</response>
    /// <response code="403">令牌角色不是 User。</response>
    /// <response code="404">当前用户记录不存在。</response>
    private static async Task<UserDto> GetUserAsync(
        [FromServices] IUserAppService userAppService,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken = default)
    {
        return await userAppService.GetAsync(currentUser.GetId(), cancellationToken);
    }

    /// <summary>
    /// 查询当前普通用户的登录账户。
    /// </summary>
    /// <remarks>
    /// 需要 User 角色的 Bearer JWT。账户 ID 来自令牌中的 account_id 声明。响应包含账户名称、发码邮箱和禁用状态。
    /// </remarks>
    /// <param name="appService">由服务端注入的账户服务。</param>
    /// <param name="currentUser">由服务端从认证上下文读取的当前用户。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回当前用户关联的站内登录账户。</response>
    /// <response code="401">缺少有效 JWT。</response>
    /// <response code="403">令牌角色不是 User。</response>
    /// <response code="404">当前账户记录不存在。</response>
    private static async Task<AccountDto> GetAccountAsync(
        [FromServices] IAccountAppService appService,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken = default
    )
    {
        return await appService.GetAsync(currentUser.FindClaimValue<Guid>("account_id"), cancellationToken);
    }
}
