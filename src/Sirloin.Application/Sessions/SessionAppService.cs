using System;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.Extensions.Options;
using Sirloin.Accounts;
using Sirloin.Users;
using Volo.Abp;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Sessions;

[UsedImplicitly]
public class SessionAppService : SirloinAppService, ISessionAppService
{
    protected virtual ISessionVerifyCodeGenerator VerifyCodeGenerator => LazyServiceProvider.LazyGetRequiredService<ISessionVerifyCodeGenerator>();

    protected virtual AdminSessionOptions AdminSessionOptions => LazyServiceProvider.LazyGetRequiredService<IOptions<AdminSessionOptions>>().Value;
    
    protected virtual SessionOptions SessionOptions => LazyServiceProvider.LazyGetRequiredService<IOptions<SessionOptions>>().Value;
    
    protected virtual ISessionJwtBuilder SessionJwtBuilder => LazyServiceProvider.LazyGetRequiredService<ISessionJwtBuilder>();

    protected virtual IAbpDistributedLock DistributedLock => LazyServiceProvider.LazyGetRequiredService<IAbpDistributedLock>();

    public async Task<VerifyingSessionDto> CreateByAdminAsync(
        CreateSessionByAdminRequest request, 
        CancellationToken cancellationToken = default)
    {
        var options = AdminSessionOptions;
        
        if (!string.Equals(request.EmailAddress, options.EmailAddress, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(SirloinErrorCodes.InvalidAdminAccountOrPassword);
        }

        var password = string.Format(options.PasswordStringFormat, DateTime.Now);
        if (!string.Equals(password, request.Password, StringComparison.Ordinal))
        {
            throw new BusinessException(SirloinErrorCodes.InvalidAdminAccountOrPassword);
        }
        
        var verifyCode = await VerifyCodeGenerator.GenerateAsync(cancellationToken);
        var now = Clock.Now;
        
        var session = new SirloinSession(GuidGenerator.Create(), SirloinSessionConst.AdminRole)
        {
            SirloinAccountId = options.AdminAccountId,
            CreationTime = now
        };
        
        session.UseEmailVerification(verifyCode, options.EmailAddress, SessionOptions.VerificationExpirationInMinutes);
        await SessionRepository.InsertAsync(session, false, cancellationToken);
        return ObjectMapper.Map<SirloinSession, VerifyingSessionDto>(session);
    }

    public async Task<VerifyingSessionDto> CreateByUserAsync(
        CreateSessionByUserRequest request, 
        CancellationToken cancellationToken = default)
    {
        var account = await AccountRepository.FindByEmailAddressAsync(request.EmailAddress.ToLower(), cancellationToken);
        
        if (account is null)
        {
            throw new BusinessException(SirloinErrorCodes.EmailAddressNotFound);
        }

        if (account.Disabled)
        {
            throw new BusinessException(SirloinErrorCodes.AccountDisabled);
        }

        var now = Clock.Now;
        var opt = SessionOptions;

        if (opt.LimitPerDay <= await SessionRepository.CountRecentVerifyingSessionAsync(account.Id, now.AddDays(-1), cancellationToken))
        {
            throw new BusinessException(SirloinErrorCodes.EmailLimitPerDayExceed);
        }

        if (opt.LimitPerHour <= await SessionRepository.CountRecentVerifyingSessionAsync(account.Id, now.AddHours(-1), cancellationToken))
        {
            throw new BusinessException(SirloinErrorCodes.EmailLimitPerHourExceed);
        }

        if(opt.LimitPerMinute <= await SessionRepository.CountRecentVerifyingSessionAsync(account.Id, now.AddMinutes(-1), cancellationToken))
        {
            throw new BusinessException(SirloinErrorCodes.EmailLimitPerMinuteExceed);
        }

        await using var locker = await DistributedLock.TryAcquireAsync($"EmailLogin:{account.Id}", cancellationToken: cancellationToken);

        if(locker is null)
        {
            throw new BusinessException(SirloinErrorCodes.EmailLimitPerMinuteExceed);
        }

        var verifyCode = await VerifyCodeGenerator.GenerateAsync(cancellationToken);
        
        var session = new SirloinSession(GuidGenerator.Create(), SirloinSessionConst.UserRole)
        {
            SirloinAccountId = account.Id,
            CreationTime = now
        };
        
        session.UseEmailVerification(verifyCode, account.EmailAddress, SessionOptions.VerificationExpirationInMinutes);
        await SessionRepository.InsertAsync(session, false, cancellationToken);
        return ObjectMapper.Map<SirloinSession, VerifyingSessionDto>(session);
    }

    public async Task<SessionVerifyResult> VerifyAsync(Guid sessionId, SessionVerifyRequest request, CancellationToken cancellationToken = default)
    {
        var session = await SessionRepository.FindAsync(sessionId, true, cancellationToken);
        
        if (session is not {CreateType: SirloinSessionCreateType.EmailVerification})
        {
            throw new EntityNotFoundException(typeof(SirloinSession), sessionId);
        }

        var role = session.GetRole();
        SessionVerifyResult result;
        var options = SessionOptions;
        if (!session.Verify(request.VerifyCode, 
                Clock.Now,options.MaxRetryCount, 
                options.SessionExpirationInMinutes,
                out var allowRetryCount))
        {
            result = new SessionVerifyFailedResult
            {
                ExpiresAt = session.ExpirationTime,
                AllowRetryCount = allowRetryCount.Value,
            };
        }
        else
        {
            string jwtToken;
            AccountDto accountDto;
            UserDto userDto;
            
            switch (role)
            {
                case SirloinSessionConst.UserRole:
                {
                    var account = await AccountRepository.GetAsync(session.SirloinAccountId, true, cancellationToken);
                    if (account.Disabled)
                    {
                        throw new BusinessException(SirloinErrorCodes.AccountDisabled);    
                    }
                
                    var user = await UserRepository.FindByAccountAsync(session.SirloinAccountId, cancellationToken);
                    if (user is null)
                    {
                        throw new BusinessException(SirloinErrorCodes.UserNotFound);
                    }
                
                    jwtToken = SessionJwtBuilder.CreateJwtForUser(session, user);
                    userDto = ObjectMapper.Map<SirloinUser, UserDto>(user);
                    accountDto = ObjectMapper.Map<SirloinAccount, AccountDto>(account);
                    break;
                }
                case SirloinSessionConst.AdminRole:
                    jwtToken = SessionJwtBuilder.CreateJwtForAdmin(session);
                    userDto = new UserDto
                    {
                        DisplayName = "管理员",
                        Id = session.SirloinAccountId,
                        StaffAccount = string.Empty
                    };
                    accountDto = new AccountDto
                    {
                        Name = "admin",
                        Id = session.SirloinAccountId,
                        EmailAddress = "admin@sirloin.com"
                    };
                    break;
                default:
                    throw new BusinessException(SirloinErrorCodes.InvalidSession, details:"Unknown role: " + role);
            }
            
            result = new SessionVerifySuccessResult
            {
                ExpiresAt = session.ExpirationTime,
                Session = ObjectMapper.Map<SirloinSession, SessionDto>(session),
                Token = jwtToken,
                User = userDto,
                Account = accountDto
            };
        }
        
        await SessionRepository.UpdateAsync(session, false, cancellationToken);
        return result;
    }

    public async Task<SessionDto> GetAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await SessionRepository.GetAsync(sessionId, true, cancellationToken);
        return ObjectMapper.Map<SirloinSession, SessionDto>(session);
    }
}