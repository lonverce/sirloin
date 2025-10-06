using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Sessions;
using Sirloin.Users;

namespace Sirloin.Controllers;

[Authorize(Roles = SirloinSessionConst.AdminRole)]
[Route("admin-api/users")]
public class UserController(IUserAppService appService) : SirloinController
{
    [HttpPost]
    public async Task<SirloinUserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        return await appService.CreateAsync(request, cancellationToken);
    }

    [HttpGet("{id}")]
    public async Task<SirloinUserDto> GetAsync([FromRoute]Guid id, CancellationToken cancellationToken = default)
    {
        return await appService.GetAsync(id, cancellationToken);
    }
}