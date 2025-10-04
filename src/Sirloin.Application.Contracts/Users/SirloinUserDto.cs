using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin.Users;

public class SirloinUserDto : EntityDto<Guid>
{
    /// <summary>
    /// 账户Id
    /// </summary>
    public Guid SirloinAccountId { get; set; }
    
    /// <summary>
    /// 显示昵称
    /// </summary>
    public required string DisplayName { get; set; }
    
    /// <summary>
    /// 中智系统员工账号
    /// </summary>
    public required string StaffAccount { get; set; }
}