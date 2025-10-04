using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Sirloin.Accounts;

public interface ISirloinAccountRepository : IBasicRepository<SirloinAccount, Guid>
{
    Task<SirloinAccount?> FindByEmailAddressAsync(string emailAddress, CancellationToken cancellationToken = default);
    
    Task<SirloinAccount?> FindByNameAsync(string name, CancellationToken cancellationToken = default);
}