using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;

namespace Sirloin;

/// <summary>
/// 普通用户通过已启用的 Sirloin 账户邮箱申请登录验证码。
/// </summary>
public class CreateSessionByUserRequest
{
    /// <summary>
    /// 已开户并启用的登录邮箱，须为合法邮箱格式且不超过 256 个字符。服务端转为小写后查找账户。
    /// </summary>
    [EmailAddress]
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
}