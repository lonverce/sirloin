using System;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.EntityFrameworkCore;
using Sirloin.Sessions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace Sirloin.Repositories;

public class SirloinSessionRepository(IDbContextProvider<ISirloinDbContext> dbContextProvider)
    : EfCoreRepository<ISirloinDbContext, SirloinSession, Guid>(dbContextProvider), ISirloinSessionRepository
{
    public async Task<int> CountRecentVerifyingSessionAsync(Guid relativeAccountId, DateTime earlyAt, CancellationToken cancellation = default)
    {
        var q = await GetQueryableAsync();
        return await q.Where(s => s.SirloinAccountId == relativeAccountId && s.CreationTime >= earlyAt).CountAsync(cancellation);
    }
}
