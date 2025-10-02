using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Users;

/// <summary>
/// 用户信息
/// </summary>
public class SirloinUser : BasicAggregateRoot<Guid>
{
    /// <summary>
    /// 账户Id
    /// </summary>
    public Guid SirloinAccountId { get; set; }
    
    /// <summary>
    /// 显示昵称
    /// </summary>
    [MaxLength(SirloinUserConst.MaxNameLength)]
    public required string DisplayName { get; set; }
    
    /// <summary>
    /// 中智系统员工账号
    /// </summary>
    [MaxLength(SirloinUserConst.MaxStaffAccountLength)]
    public required string StaffAccount { get; set; }
}