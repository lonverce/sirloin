using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;

namespace Sirloin;

/// <summary>
/// 通过服务器预先配置的管理员邮箱申请登录验证码。
/// </summary>
public class CreateSessionByAdminRequest
{
    /// <summary>
    /// 管理员邮箱，须为合法邮箱格式且不超过 256 个字符。服务端忽略大小写比较，并将邮件发往配置中的地址。
    /// </summary>
    [EmailAddress]
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
}