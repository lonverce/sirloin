using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Sessions;

namespace Sirloin.Controllers;

[Authorize(Roles = SirloinSessionConst.AdminRole, AuthenticationSchemes = "LocalAdmin,Bearer")]
[Route("admin-api/users")]
public class UserController(IUserAppService appService) : SirloinController
{
    [HttpPost]
    public async Task<UserDto> CreateAsync([FromBody]CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        return await appService.CreateAsync(request, cancellationToken);
    }

    [HttpGet("{id}")]
    public async Task<UserDto> GetAsync([FromRoute]Guid id, CancellationToken cancellationToken = default)
    {
        return await appService.GetAsync(id, cancellationToken);
    }
}