using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;

namespace Sirloin;

/// <summary>
/// 向已配置的管理员邮箱申请登录验证码。
/// </summary>
public class CreateSessionByAdminRequest
{
    /// <summary>
    /// 必须与服务器配置的管理员邮箱匹配，比较时忽略大小写。
    /// </summary>
    [EmailAddress]
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
}