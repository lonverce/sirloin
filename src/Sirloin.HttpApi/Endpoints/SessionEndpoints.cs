using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Sirloin.Endpoints;

internal static class SessionEndpoints
{
    internal static void Map(RouteGroupBuilder adminApi, RouteGroupBuilder userApi)
    {
        var adminSessions = adminApi.MapGroup("/sessions").WithTags("Session").AllowAnonymous();
        var userSessions = userApi.MapGroup("/sessions").WithTags("Session").AllowAnonymous();

        adminSessions.MapPost("", CreateByAdminAsync);
        userSessions.MapPost("", CreateByUserAsync);
        adminSessions.MapPost("/{id}/verification", VerifyAsync);
        userSessions.MapPost("/{id}/verification", VerifyAsync);
    }

    /// <summary>
    /// 向管理员邮箱申请登录验证码。
    /// </summary>
    /// <remarks>
    /// 匿名调用。邮箱必须与服务器配置的管理员邮箱匹配，比较忽略大小写，验证码发往该配置地址。申请成功只创建待验证会话。保存返回的 id，在 POST /admin-api/sessions/{id}/verification 提交邮箱验证码。邮箱不匹配返回 SE:InvalidAdminAccountOrPassword。邮件发送失败时不要使用本次会话继续验证。
    /// </remarks>
    /// <param name="request">仅提交管理员邮箱。调试环境可能通过服务端日志提供验证码，正常环境由邮件投递。</param>
    /// <param name="sessionAppService">登录会话应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回待验证会话、会话 ID 和验证码截止时间。</response>
    /// <response code="400">请求体格式或邮箱字段无效。</response>
    /// <response code="403">邮箱与配置不匹配，或验证码邮件发送失败。</response>
    private static async Task<VerifyingSessionDto> CreateByAdminAsync(
        [FromServices] ISessionAppService sessionAppService,
        [FromBody] CreateSessionByAdminRequest request,
        CancellationToken cancellationToken = default)
    {
        var session = await sessionAppService.CreateByAdminAsync(request, cancellationToken);
        return session;
    }

    /// <summary>
    /// 向普通用户的账户邮箱申请登录验证码。
    /// </summary>
    /// <remarks>
    /// 匿名调用。使用管理员开户时绑定的已启用邮箱。发码受每分钟、每小时和每日的服务器配置限制，收到 SE:EmailLimitPerMinuteExceed、SE:EmailLimitPerHourExceed 或 SE:EmailLimitPerDayExceed 后应等待对应窗口，避免反复申请。申请成功后，将返回的 id 用于 POST /user-api/sessions/{id}/verification。
    /// </remarks>
    /// <param name="request">只提交普通用户已开户的邮箱。服务端转为小写查找账户。</param>
    /// <param name="sessionAppService">登录会话应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回待验证会话、会话 ID 和验证码截止时间。</response>
    /// <response code="400">请求体格式或邮箱字段无效。</response>
    /// <response code="403">账户未找到或禁用、发送频率超限，或验证码邮件发送失败。</response>
    private static async Task<VerifyingSessionDto> CreateByUserAsync(
        [FromServices] ISessionAppService sessionAppService,
        [FromBody] CreateSessionByUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var session = await sessionAppService.CreateByUserAsync(request, cancellationToken);
        return session;
    }

    /// <summary>
    /// 使用邮箱验证码验证登录会话并取得 JWT。
    /// </summary>
    /// <remarks>
    /// 匿名调用。使用同组验证码申请接口返回的会话 ID，令牌角色由会话决定。先判断响应中的字符串 success。值 true 时保存 token，后续发送 Authorization: Bearer &lt;token&gt;。值 false 时读取 allowRetryCount 与 expiresAt，次数已用完就停止重试。过期、次数超限或不可验证的会话可能返回业务错误，此时重新申请验证码。
    /// </remarks>
    /// <param name="id">验证码申请响应中的站内会话 GUID，与邮箱收到的验证码属于同一次申请。</param>
    /// <param name="request">提交邮箱收到的验证码字符串。</param>
    /// <param name="sessionAppService">登录会话应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回验证结果：success 为字符串 true 时附带 JWT，为字符串 false 时附带剩余可尝试次数。</response>
    /// <response code="400">请求体格式错误，或会话 ID 格式无效。</response>
    /// <response code="403">验证码过期、尝试次数超限、会话状态不允许验证，或普通账户已被禁用。</response>
    /// <response code="404">该会话不存在，或该会话不属于邮箱验证方式。</response>
    private static async Task<Ok<SessionVerifyResult>> VerifyAsync(
        [FromServices] ISessionAppService sessionAppService,
        [FromRoute] Guid id,
        [FromBody] SessionVerifyRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await sessionAppService.VerifyAsync(id, request, cancellationToken);
        return TypedResults.Ok<SessionVerifyResult>(result);
    }
}
