using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;
using Sirloin.Users;

namespace Sirloin;

/// <summary>
/// 管理员开户请求。后端同时创建并启用一个登录账户和一条关联的用户资料。
/// </summary>
public class CreateUserRequest
{
    /// <summary>
    /// 站内登录账户名称，最长 50 个字符。去除首尾空白后必须唯一。
    /// </summary>
    [MaxLength(SirloinAccountConst.MaxNameLength)]
    public required string AccountName { get; set; }
    
    /// <summary>
    /// 登录验证码投递邮箱，最长 256 个字符。后台转为小写、去除首尾空白后检查唯一性。请传入可正常收信的地址。
    /// </summary>
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
    
    /// <summary>
    /// 站内展示昵称，最长 10 个字符。去除首尾空白后必须唯一。
    /// </summary>
    [MaxLength(SirloinUserConst.MaxNameLength)]
    public required string UserDisplayName { get; set; }
    
    /// <summary>
    /// 绑定的中智员工账号，必须恰好为 9 位大写英文字母或数字，且只能绑定一个站内用户。
    /// </summary>
    [RegularExpression(SirloinUserConst.StaffAccountRegexPattern)]
    public required string StaffAccount { get; set; }
}