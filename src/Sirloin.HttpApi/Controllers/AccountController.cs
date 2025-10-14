using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Sessions;

namespace Sirloin.Controllers;

[Authorize(Roles = SirloinSessionConst.AdminRole, AuthenticationSchemes = "LocalAdmin,Bearer")]
[Route("/admin-api/accounts")]
public class AccountController(IAccountAppService appService) : SirloinController
{
    [HttpGet("{id}")]
    public async Task<AccountDto> GetAsync([FromRoute]Guid id, CancellationToken cancellationToken = default)
    {
        return await appService.GetAsync(id, cancellationToken);
    }

    [HttpPost("{id}/disable")]
    public async Task<AccountDto> DisableAsync([FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        return await appService.DisableAsync(id, cancellationToken);
    }

    [HttpPost("{id}/enable")]
    public async Task<AccountDto> EnableAsync([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        return await appService.EnableAsync(id, cancellationToken);
    }
}