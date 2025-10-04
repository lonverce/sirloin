using System;
using System.Diagnostics.CodeAnalysis;
using Sirloin.Sessions.Events;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Sessions;

/// <summary>
/// 登录会话
/// </summary>
public class SirloinSession : AggregateRoot<Guid>, IHasCreationTime
{
    public required Guid SirloinAccountId { get; init; }
    
    public SirloinSessionCreateType CreateType { get; private set; }
    
    public SirloinSessionStatus Status { get; private set; }
    
    public required DateTime CreationTime { get; init; }
    
    public DateTime ExpirationTime { get; private set; }
    
    public DateTime? VerifyTime { get; private set; }
    
    public SirloinSession(Guid id, string role) : base(id)
    {
        CreateType = SirloinSessionCreateType.Unknown;
        Status = SirloinSessionStatus.Invalid;
        this.SetProperty("Role", role);
    }
    
    private SirloinSession(){}

    public string GetRole()
    {
        return this.GetProperty<string>("Role")!;
    }

    public void UseEmailVerification(string code, string emailAddress)
    {
        if (Status != SirloinSessionStatus.Invalid || CreateType != SirloinSessionCreateType.Unknown)
        {
            throw new InvalidOperationException("This session has already been verified.");
        }

        CreateType = SirloinSessionCreateType.EmailVerification;
        Status = SirloinSessionStatus.Verifying;
        this.SetProperty("EmailAddress", emailAddress);
        this.SetProperty("VerifyCode", code);
        
        const int validInternalMinutes = SirloinSessionConst.ValidIntervalMinutes;
        ExpirationTime = CreationTime.AddMinutes(validInternalMinutes);
        
        AddLocalEvent(new SirloinSessionVerifyingByEmailEvent(Id, emailAddress, code, validInternalMinutes));
    }

    public bool Verify(string code, DateTime verifyTime, [NotNullWhen(false)] out int? allowRetryCount)
    {
        if (CreateType != SirloinSessionCreateType.EmailVerification )
        {
            throw new InvalidOperationException("This session does not have a verification code.");
        }
        allowRetryCount = null;
        var verifyCode = this.GetProperty<string>("VerifyCode");
        
        // 保持幂等性
        if (Status == SirloinSessionStatus.Verified)
        {
            if (verifyCode == code)
            {
                if (verifyTime < ExpirationTime)
                {
                    return true;
                }
                
                throw new BusinessException(SirloinErrorCodes.SessionExpired);
            }
        }
        
        if (Status != SirloinSessionStatus.Verifying)
        {
            throw new BusinessException(SirloinErrorCodes.SessionWrongStatus);
        }
        
        var retryCount = this.GetProperty("VerifyCodeRetry", 0);
        if (retryCount >= SirloinSessionConst.MaxRetryCount)
        {
            throw new BusinessException(SirloinErrorCodes.MaxRetryCountExceeded);
        }

        if (verifyCode != code)
        {
            retryCount += 1;
            this.SetProperty("VerifyCodeRetry", retryCount);
            allowRetryCount = SirloinSessionConst.MaxRetryCount - retryCount;
            return false;
        }

        if (verifyTime >= ExpirationTime)
        {
            throw new BusinessException(SirloinErrorCodes.VerifyExpired);
        }

        VerifyTime = verifyTime;
        ExpirationTime = verifyTime.AddDays(1);
        Status = SirloinSessionStatus.Verified;
        return true;
    }
}