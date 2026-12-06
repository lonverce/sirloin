using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sirloin.Accounts;
using Sirloin.EntityFrameworkCore;
using Sirloin.Users;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sirloin.Repositories;

public class SirloinUserRepository(IDbContextProvider<ISirloinDbContext> dbContextProvider)
    : EfCoreRepository<ISirloinDbContext, SirloinUser, Guid>(dbContextProvider), ISirloinUserRepository
{
    public async Task<List<(SirloinUser User, SirloinAccount? Account)>> GetManagementPageAsync(int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var users = (await GetQueryableAsync()).AsNoTracking();
        var accounts = dbContext.Accounts.AsNoTracking();

        // 左连接保留缺少关联账户的历史用户，分页顺序只依赖用户自身字段。
        var query = from user in users
            join account in accounts on user.SirloinAccountId equals account.Id into linkedAccounts
            from account in linkedAccounts.DefaultIfEmpty()
            orderby user.CreationTime descending, user.Id descending
            select new { User = user, Account = (SirloinAccount?)account };

        var page = await query.Skip(skipCount).Take(maxResultCount).ToListAsync(cancellationToken);
        return [.. page.Select(item => (item.User, item.Account))];
    }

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
