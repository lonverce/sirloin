using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Accounts;

/// <summary>
/// 账户
/// </summary>
public class SirloinAccount : BasicAggregateRoot<Guid>
{
    /// <summary>
    /// 登录账号
    /// </summary>
    [MaxLength(SirloinAccountConst.MaxNameLength)]
    public required string Name { get; set; }
    
    [MaxLength(SirloinAccountConst.PasswordMd5Length)]
    public string? PasswordMd5 { get; set; }
    
    /// <summary>
    /// 邮箱地址，用于登陆
    /// </summary>
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
    
    /// <summary>
    /// 是否已禁用
    /// </summary>
    public bool Disabled { get; set; }
}