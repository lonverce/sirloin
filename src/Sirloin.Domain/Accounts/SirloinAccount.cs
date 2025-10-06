using System;
using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;
using Sirloin.Accounts.Events;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Accounts;

/// <summary>
/// 账户
/// </summary>
public class SirloinAccount : AggregateRoot<Guid>, IHasCreationTime
{
    /// <summary>
    /// 登录账号
    /// </summary>
    [MaxLength(SirloinAccountConst.MaxNameLength)]
    public required string Name { get; init; }
    
    [MaxLength(SirloinAccountConst.PasswordMd5Length)]
    public string? PasswordMd5 { get; private set; }
    
    /// <summary>
    /// 邮箱地址，用于登陆
    /// </summary>
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; init; }
    
    /// <summary>
    /// 是否已禁用
    /// </summary>
    public bool Disabled { get; private set; }

    /// <summary>
    /// 创建日期
    /// </summary>
    public required DateTime CreationTime { get; init; }

    public SirloinAccount(Guid id) : base(id)
    {
        Disabled = true;
    }
    
    [UsedImplicitly]
    private SirloinAccount(){}

    public void Disable()
    {
        if (Disabled)
        {
            return;
        }
        
        Disabled = true;
        AddLocalEvent(new SirloinAccountDisabledEvent(Id));
    }

    public void Enable()
    {
        if (!Disabled)
        {
            return;
        }
        
        Disabled = false;
        AddLocalEvent(new SirloinAccountEnabledEvent(Id));
    }
}