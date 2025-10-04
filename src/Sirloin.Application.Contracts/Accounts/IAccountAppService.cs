using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Sirloin.Accounts;

public interface IAccountAppService : IApplicationService
{
    Task<SirloinAccountDto> GetAsync(Guid accountId, CancellationToken cancellationToken = default);
    
    Task<SirloinAccountDto> DisableAsync(Guid accountId, CancellationToken cancellationToken = default);
    
    Task<SirloinAccountDto> EnableAsync(Guid accountId, CancellationToken cancellationToken = default);
}