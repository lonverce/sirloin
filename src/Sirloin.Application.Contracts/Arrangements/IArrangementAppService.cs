using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace Sirloin.Arrangements;

public interface IArrangementAppService
{
    Task<PagedResultDto<ArrangementListDto>> GetPageAsync(
        SearchArrangementListRequest request, 
        CancellationToken cancellationToken = default);
    
    Task<ArrangementDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    
    Task ReloadAsync(CancellationToken cancellationToken = default);
    
    Task<ArrangementDto> UpdateAsync(Guid id, UpdateArrangementRequest request, CancellationToken cancellationToken = default); 
}