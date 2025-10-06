using System;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Sirloin.Accounts;
using Volo.Abp;

namespace Sirloin.Users;

[UsedImplicitly]
public class UserAppService : SirloinAppService, IUserAppService
{
    public async Task<SirloinUserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.EmailAddress.ToLower().Trim();
        var existedAccount = await AccountRepository.FindByEmailAddressAsync(email, cancellationToken);
        
        if (existedAccount is not null)
        {
            throw new BusinessException(SirloinErrorCodes.EmailAddressInUsed);
        }

        var accountName = request.AccountName.Trim();
        existedAccount = await AccountRepository.FindByNameAsync(accountName, cancellationToken);

        if (existedAccount is not null)
        {
            throw new BusinessException(SirloinErrorCodes.AccountNameInUsed);
        }

        var displayName = request.UserDisplayName.Trim();
        var exitedUser = await UserRepository.FindByDisplayNameAsync(displayName, cancellationToken);

        if (exitedUser is not null)
        {
            throw new BusinessException(SirloinErrorCodes.UserDisplayNameInUsed);
        }
        
        var staffAccountName = request.StaffAccount;
        exitedUser = await UserRepository.FindByStaffAccountAsync(staffAccountName, cancellationToken);

        if (exitedUser is not null)
        {
            throw new BusinessException(SirloinErrorCodes.UserStaffAccountInUsed);
        }

        var now = Clock.Now;
        var account = new SirloinAccount(GuidGenerator.Create())
        {
            Name = accountName,
            EmailAddress = email,
            CreationTime = now
        };
        
        var user = new SirloinUser(GuidGenerator.Create(), staffAccountName)
        {
            SirloinAccountId = account.Id,
            DisplayName = displayName,
            CreationTime = now,
        };

        account.Enable();
        await AccountRepository.InsertAsync(account, false, cancellationToken);
        await UserRepository.InsertAsync(user, false, cancellationToken);
        var userDto = ObjectMapper.Map<SirloinUser, SirloinUserDto>(user);
        return userDto;
    }

    public async Task<SirloinUserDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await UserRepository.GetAsync(userId, true, cancellationToken);
        return ObjectMapper.Map<SirloinUser, SirloinUserDto>(user);
    }
}