using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Sessions;
using Volo.Abp.Users;

namespace Sirloin.Controllers;

[Route("/api/sessions")]
public class SessionController(ISessionAppService sessionAppService) : SirloinController
{
    [AllowAnonymous]
    [HttpPost("by-admin")]
    public async Task<SirloinVerifyingSessionDto> CreateByAdminAsync(
        [FromBody]CreateSessionByAdminRequest request, 
        CancellationToken cancellationToken = default)
    {
        var session = await sessionAppService.CreateByAdminAsync(request, cancellationToken);
        return session;
    }
    
    [AllowAnonymous]
    [HttpPost("by-user")]
    public async Task<SirloinVerifyingSessionDto> CreateByUserAsync(
        [FromBody]CreateSessionByUserRequest request, 
        CancellationToken cancellationToken = default)
    {
        var session = await sessionAppService.CreateByUserAsync(request, cancellationToken);
        return session;
    }

    [AllowAnonymous]
    [HttpPost("{id}/verification")]
    public async Task<SirloinSessionVerifyResult> VerifyAsync(
        [FromRoute]Guid id,
        [FromBody]SessionVerifyRequest request,
        CancellationToken cancellationToken = default)
    {
        return await sessionAppService.VerifyAsync(id, request, cancellationToken);
    }
}