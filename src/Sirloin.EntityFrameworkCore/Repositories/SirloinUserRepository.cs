using System;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.EntityFrameworkCore;
using Sirloin.Users;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sirloin.Repositories;

public class SirloinUserRepository(IDbContextProvider<ISirloinDbContext> dbContextProvider)
    : EfCoreRepository<ISirloinDbContext, SirloinUser, Guid>(dbContextProvider), ISirloinUserRepository
{
    public async Task<SirloinUser?> FindByAccountAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        return await FindAsync(user => user.SirloinAccountId == accountId, true, cancellationToken);
    }

    public async Task<SirloinUser?> FindByDisplayNameAsync(string displayName, CancellationToken cancellationToken = default)
    {
        return await FindAsync(user => user.DisplayName == displayName, true, cancellationToken);
    }

    public async Task<SirloinUser?> FindByStaffAccountAsync(string staffAccount, CancellationToken cancellationToken = default)
    {
        return await FindAsync(user => user.StaffAccount == staffAccount, true, cancellationToken);
    }
}