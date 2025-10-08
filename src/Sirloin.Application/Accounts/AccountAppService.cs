using System;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;

namespace Sirloin.Accounts;

[UsedImplicitly]
public class AccountAppService : SirloinAppService, IAccountAppService
{
    public async Task<AccountDto> GetAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var account = await AccountRepository.GetAsync(accountId, true, cancellationToken);
        return ObjectMapper.Map<SirloinAccount, AccountDto>(account);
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