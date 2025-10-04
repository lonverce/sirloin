using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Sirloin.Users;

public interface ISirloinUserRepository : IBasicRepository<SirloinUser, Guid>
{
    Task<SirloinUser?> FindByAccountAsync(Guid accountId, CancellationToken cancellationToken = default);
    
    Task<SirloinUser?> FindByDisplayNameAsync(string displayName, CancellationToken cancellationToken = default);
    
    Task<SirloinUser?> FindByStaffAccountAsync(string staffAccount, CancellationToken cancellationToken = default);
}