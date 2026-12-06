using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// Sirloin 登录账户信息。继承的 id 是站内账户 GUID，用于管理端账户查询、启用和禁用。
/// </summary>
public class AccountDto : EntityDto<Guid>
{
    /// <summary>
    /// 站内账户名称，由管理员开户时设置。
    /// </summary>
    public required string Name { get; set; }
    
    /// <summary>
    /// 登录验证码投递邮箱。普通账户的邮箱在开户时转为小写并去除首尾空白。
    /// </summary>
    public required string EmailAddress { get; set; }
    
    /// <summary>
    /// true 表示普通账户已禁用，无法申请验证码或通过会话验证取得新令牌。false 表示账户已启用。
    /// </summary>
    public bool Disabled { get; set; }
}