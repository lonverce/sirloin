namespace Sirloin.Accounts;

[UsedImplicitly]
public class AccountAppService(IEntityCache<SirloinAccountCacheItem, Guid> accountCache)
    : SirloinAppService, IAccountAppService
{
    public async Task<AccountDto> GetAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        if (HasTransactionalUnitOfWork)
        {
            var account = await AccountRepository.GetAsync(accountId, cancellationToken: cancellationToken);
            return ObjectMapper.Map<SirloinAccount, AccountDto>(account);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var cachedAccount = await accountCache.GetAsync(accountId);
        return ObjectMapper.Map<SirloinAccountCacheItem, AccountDto>(cachedAccount);
    }

    public async Task<AccountDto> DisableAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var account = await AccountRepository.GetAsync(accountId, true, cancellationToken);
        account.Disable();  
        await AccountRepository.UpdateAsync(account, false, cancellationToken);
        return ObjectMapper.Map<SirloinAccount, AccountDto>(account);
    }

    public async Task<AccountDto> EnableAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var account = await AccountRepository.GetAsync(accountId, true, cancellationToken);
        account.Enable();
        await AccountRepository.UpdateAsync(account, false, cancellationToken);
        return ObjectMapper.Map<SirloinAccount, AccountDto>(account);
    }
}
