namespace Sirloin;

/// <summary>
/// 邮箱验证码验证请求。会话 ID 放在路径中，请求体提供该会话收到的验证码。
/// </summary>
public class SessionVerifyRequest
{
    /// <summary>
    /// 邮箱收到的六位数字验证码，以字符串传输。它与申请验证码时取得的会话 ID 配套使用。
    /// </summary>
    public required string VerifyCode { get; set; }
}