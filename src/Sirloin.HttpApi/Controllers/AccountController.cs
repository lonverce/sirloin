using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Accounts;
using Sirloin.Sessions;

namespace Sirloin.Controllers;

[Authorize(Roles = SirloinSessionConst.AdminRole)]
[Route("/admin-api/accounts")]
public class AccountController(IAccountAppService appService) : SirloinController
{
    [HttpGet("{id}")]
    public async Task<SirloinAccountDto> GetAsync([FromRoute]Guid id, CancellationToken cancellationToken = default)
    {
        return await appService.GetAsync(id, cancellationToken);
    }

    [HttpPost("{id}/disable")]
    public async Task<SirloinAccountDto> DisableAsync([FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        return await appService.DisableAsync(id, cancellationToken);
    }

    [HttpPost("{id}/enable")]
    public async Task<SirloinAccountDto> EnableAsync([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        return await appService.EnableAsync(id, cancellationToken);
    }
}