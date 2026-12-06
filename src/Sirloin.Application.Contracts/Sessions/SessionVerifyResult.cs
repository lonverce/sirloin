using System;
using System.Text.Json.Serialization;

namespace Sirloin;

/// <summary>
/// 验证码验证结果，由 success 的字符串值 true 或 false 区分分支。HTTP 200 可能表示验证码错误。
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "success")]
[JsonDerivedType(typeof(SessionVerifyFailedResult), "false")]
[JsonDerivedType(typeof(SessionVerifySuccessResult), "true")]
public abstract class SessionVerifyResult
{
    /// <summary>
    /// 成功时为已验证会话及当前 JWT 的到期时间。失败时为验证码会话的到期时间。
    /// </summary>
    public DateTime ExpiresAt { get; set; }
}

/// <summary>
/// 验证码不匹配时的验证结果，success 等于字符串 false。
/// </summary>
public class SessionVerifyFailedResult : SessionVerifyResult
{
    /// <summary>
    /// 本次错误已计入后的剩余尝试次数。为 0 时应停止继续验证本会话。
    /// </summary>
    public int AllowRetryCount { get; set; }
}

/// <summary>
/// 验证码验证成功时的结果，success 等于字符串 true。
/// </summary>
public class SessionVerifySuccessResult : SessionVerifyResult
{
    /// <summary>
    /// 服务端签发的 JWT 原文。后续请求使用 Authorization 头，值为 Bearer 后跟空格和此令牌。
    /// </summary>
    public required string Token { get; set; }
    
    /// <summary>
    /// 验证后的会话详情，含实际角色和到期时间。
    /// </summary>
    public required SessionDto Session { get; set; }
    
    /// <summary>
    /// 普通用户资料，管理员登录则返回用于展示的管理员资料。
    /// </summary>
    public required UserDto User { get; set; }
    
    /// <summary>
    /// 登录账户信息。管理员登录返回用于展示的管理员账户信息，发码地址由服务端配置决定。
    /// </summary>
    public required AccountDto Account { get; set; }
}