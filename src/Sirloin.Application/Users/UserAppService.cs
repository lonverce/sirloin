namespace Sirloin.Users;

[UsedImplicitly]
public class UserAppService(
    IEntityCache<SirloinUserCacheItem, Guid> userCache,
    IEntityCache<SirloinAccountCacheItem, Guid> accountCache) : SirloinAppService, IUserAppService
{
    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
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
        var userDto = ObjectMapper.Map<SirloinUser, UserDto>(user);
        return userDto;
    }

    public async Task<UserDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (HasTransactionalUnitOfWork)
        {
            var user = await UserRepository.GetAsync(userId, cancellationToken: cancellationToken);
            return ObjectMapper.Map<SirloinUser, UserDto>(user);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var cachedUser = await userCache.GetAsync(userId);
        return ObjectMapper.Map<SirloinUserCacheItem, UserDto>(cachedUser);
    }

    public async Task<AdminUserListResultDto> GetAdminListAsync(int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var totalCount = await UserRepository.GetCountAsync(cancellationToken);
        var page = await UserRepository.GetManagementPageAsync(skipCount, maxResultCount, cancellationToken);
        return new AdminUserListResultDto
        {
            TotalCount = totalCount,
            Items = page.Select(item => new AdminUserListItemDto
            {
                Id = item.User.Id,
                SirloinAccountId = item.User.SirloinAccountId,
                DisplayName = item.User.DisplayName,
                StaffAccount = item.User.StaffAccount,
                Account = item.Account is null ? null : ObjectMapper.Map<SirloinAccount, AccountDto>(item.Account)
            }).ToList()
        };
    }

    public async Task<AdminUserDetailDto> GetAdminDetailAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await GetAsync(userId, cancellationToken);

        AccountDto? account;
        if (HasTransactionalUnitOfWork)
        {
            var storedAccount = await AccountRepository.FindAsync(user.SirloinAccountId, cancellationToken: cancellationToken);
            account = storedAccount is null ? null : ObjectMapper.Map<SirloinAccount, AccountDto>(storedAccount);
        }
        else
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cachedAccount = await accountCache.FindAsync(user.SirloinAccountId);
            account = cachedAccount is null ? null : ObjectMapper.Map<SirloinAccountCacheItem, AccountDto>(cachedAccount);
        }

        return new AdminUserDetailDto
        {
            Id = user.Id,
            SirloinAccountId = user.SirloinAccountId,
            DisplayName = user.DisplayName,
            StaffAccount = user.StaffAccount,
            Account = account,
            LastLoginTime = await SessionRepository.FindLastSuccessfulUserLoginAsync(user.SirloinAccountId, cancellationToken)
        };
    }
}
