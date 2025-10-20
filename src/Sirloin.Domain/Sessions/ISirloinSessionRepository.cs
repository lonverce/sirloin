using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Sirloin.Sessions;

public interface ISirloinSessionRepository : IBasicRepository<SirloinSession, Guid>
{
    Task<int> CountRecentVerifyingSessionAsync(Guid relativeAccountId, DateTime earlyAt, CancellationToken cancellation = default);
}