using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sirloin;

public interface IArrangementAppService
{
    Task<List<ArrangementListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    
    Task<ArrangementDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    
    Task ReloadAsync(CancellationToken cancellationToken = default);
    
    Task<ArrangementDto> UpdateAsync(Guid id, UpdateArrangementRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}