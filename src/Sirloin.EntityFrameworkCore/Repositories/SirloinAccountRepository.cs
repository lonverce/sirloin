using System;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Accounts;
using Sirloin.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sirloin.Repositories;

public class SirloinAccountRepository(IDbContextProvider<ISirloinDbContext> dbContextProvider)
    : EfCoreRepository<ISirloinDbContext, SirloinAccount, Guid>(dbContextProvider), ISirloinAccountRepository
{
    public async Task<SirloinAccount?> FindByEmailAddressAsync(string emailAddress, CancellationToken cancellationToken = default)
    {
        return await FindAsync(account => account.EmailAddress == emailAddress, true, cancellationToken);
    }

    public async Task<SirloinAccount?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await FindAsync(account => account.Name == name, true, cancellationToken);
    }
}