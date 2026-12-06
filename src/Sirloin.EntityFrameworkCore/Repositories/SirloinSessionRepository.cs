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

    public async Task<DateTime?> FindLastSuccessfulUserLoginAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var sessions = (await GetQueryableAsync()).AsNoTracking()
            .Where(session => session.SirloinAccountId == accountId && session.Status == SirloinSessionStatus.Verified &&
                session.VerifyTime != null)
            .OrderByDescending(session => session.VerifyTime);

        // 角色保存在扩展属性中。先由数据库给成功会话排序，再读到首条普通用户记录即停止。
        await foreach (var session in sessions.AsAsyncEnumerable().WithCancellation(cancellationToken))
        {
            if (session.GetRole() == SirloinSessionConst.UserRole)
            {
                return session.VerifyTime;
            }
        }

        return null;
    }
}
