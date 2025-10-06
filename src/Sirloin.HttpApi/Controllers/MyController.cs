using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Accounts;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.Users;

namespace Sirloin.Controllers;

public class MyController : SirloinController
{
    protected Guid CurrentSirloinSessionId => Guid.Parse(CurrentUser.GetSessionId());

    protected Guid CurrentSirloinUserId => CurrentUser.GetId();

    protected Guid CurrentSirloinAccountId => CurrentUser.FindClaimValue<Guid>("account_id");
    
    [Authorize]
    [HttpGet("/user-api/my/session")]
    [HttpGet("/admin-api/my/session")]
    public async Task<SirloinSessionDto> GetCurrentSessionAsync(
        [FromServices]ISessionAppService sessionAppService,
        CancellationToken cancellationToken = default)
    {
        return await sessionAppService.GetAsync(CurrentSirloinSessionId, cancellationToken);
    }

    [Authorize(Roles = SirloinSessionConst.UserRole)]
    [HttpGet("/user-api/my/user")]
    public async Task<SirloinUserDto> GetUserAsync(
        [FromServices]IUserAppService userAppService,
        CancellationToken cancellationToken = default
        )
    {
        return await userAppService.GetAsync(CurrentSirloinUserId, cancellationToken);
    }
    
    [Authorize(Roles = SirloinSessionConst.UserRole)]
    [HttpGet("/user-api/my/account")]
    public async Task<SirloinAccountDto> GetAccountAsync(
        [FromServices]IAccountAppService appService,
        CancellationToken cancellationToken = default
    )
    {
        return await appService.GetAsync(CurrentSirloinAccountId, cancellationToken);
    }
}