using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Sirloin.Users;

public interface ISirloinUserRepository : IBasicRepository<SirloinUser, Guid>
{
    Task<List<SirloinUser>> FindByAccountAsync(Guid accountId, CancellationToken cancellationToken = default);
}