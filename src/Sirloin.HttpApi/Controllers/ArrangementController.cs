using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Arrangements;
using Sirloin.Sessions;
using Volo.Abp.Application.Dtos;

namespace Sirloin.Controllers;

[Authorize(Roles = SirloinSessionConst.UserRole)]
[Route("/user-api/arrangements")]
public class ArrangementController(IArrangementAppService appService) : SirloinController
{
    [HttpGet]
    public async Task<PagedResultDto<ArrangementListDto>> GetListAsync(
        [FromQuery]SearchArrangementListRequest request,
        CancellationToken cancellationToken = default)
    {
        return await appService.GetPageAsync(request, cancellationToken);
    }

    [HttpGet("{id:guid}")]
    public async Task<ArrangementDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await appService.GetAsync(id, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    public async Task<ArrangementDto> UpdateAsync(Guid id, [FromBody]UpdateArrangementRequest request,
        CancellationToken cancellationToken = default)
    {
        return await appService.UpdateAsync(id, request, cancellationToken);
    }
    
    [HttpDelete("{id:guid}")]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await appService.DeleteAsync(id, cancellationToken);
    }

    [HttpPost("reload")]
    public async Task ReloadAsync(CancellationToken cancellationToken = default)
    {
        await appService.ReloadAsync(cancellationToken);
    }
}