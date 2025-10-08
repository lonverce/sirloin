using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Sessions;

namespace Sirloin.Controllers;

public class SessionController(ISessionAppService sessionAppService) : SirloinController
{
    [AllowAnonymous]
    [HttpPost("/admin-api/sessions")]
    public async Task<VerifyingSessionDto> CreateByAdminAsync(
        [FromBody]CreateSessionByAdminRequest request, 
        CancellationToken cancellationToken = default)
    {
        var session = await sessionAppService.CreateByAdminAsync(request, cancellationToken);
        return session;
    }
    
    [AllowAnonymous]
    [HttpPost("/user-api/sessions")]
    public async Task<VerifyingSessionDto> CreateByUserAsync(
        [FromBody]CreateSessionByUserRequest request, 
        CancellationToken cancellationToken = default)
    {
        var session = await sessionAppService.CreateByUserAsync(request, cancellationToken);
        return session;
    }

    [AllowAnonymous]
    [HttpPost("/user-api/sessions/{id}/verification")]
    [HttpPost("/admin-api/sessions/{id}/verification")]
    public async Task<SessionVerifyResult> VerifyAsync(
        [FromRoute]Guid id,
        [FromBody]SessionVerifyRequest request,
        CancellationToken cancellationToken = default)
    {
        return await sessionAppService.VerifyAsync(id, request, cancellationToken);
    }
}