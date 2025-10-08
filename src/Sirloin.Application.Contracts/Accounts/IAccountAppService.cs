using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Sirloin;

public interface IAccountAppService : IApplicationService
{
    Task<AccountDto> GetAsync(Guid accountId, CancellationToken cancellationToken = default);
    
    Task<AccountDto> DisableAsync(Guid accountId, CancellationToken cancellationToken = default);
    
    Task<AccountDto> EnableAsync(Guid accountId, CancellationToken cancellationToken = default);
}