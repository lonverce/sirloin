using System;
using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;
using Sirloin.Users.Events;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Users;

/// <summary>
/// 用户信息
/// </summary>
public class SirloinUser : AggregateRoot<Guid>, IHasCreationTime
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
    [StringLength(SirloinUserConst.StaffAccountLength)]
    public string StaffAccount { get; private init; }

    public required DateTime CreationTime { get; init; }

    public SirloinUser(Guid id, string staffAccount) : base(id)
    {
        if (!SirloinUserConst.StaffAccountRegex().IsMatch(staffAccount))
        {
            throw new BusinessException(SirloinErrorCodes.InvalidStaffAccount)
                .WithData("StaffAccount", staffAccount);
        }
        
        StaffAccount = staffAccount;
        base.AddLocalEvent(new SirloinUserCreatedEvent(id, staffAccount));
    }
    
    [UsedImplicitly]
    private SirloinUser(){}
}