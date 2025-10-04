using System;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;

namespace Sirloin.Accounts;

[UsedImplicitly]
public class AccountAppService : SirloinAppService, IAccountAppService
{
    public async Task<SirloinAccountDto> GetAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var account = await AccountRepository.GetAsync(accountId, true, cancellationToken);
        return ObjectMapper.Map<SirloinAccount, SirloinAccountDto>(account);
    }

    public async Task<SirloinAccountDto> DisableAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var account = await AccountRepository.GetAsync(accountId, true, cancellationToken);
        account.Disable();  
        await AccountRepository.UpdateAsync(account, false, cancellationToken);
        return ObjectMapper.Map<SirloinAccount, SirloinAccountDto>(account);
    }

    public async Task<SirloinAccountDto> EnableAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var account = await AccountRepository.GetAsync(accountId, true, cancellationToken);
        account.Enable();
        await AccountRepository.UpdateAsync(account, false, cancellationToken);
        return ObjectMapper.Map<SirloinAccount, SirloinAccountDto>(account);
    }
}