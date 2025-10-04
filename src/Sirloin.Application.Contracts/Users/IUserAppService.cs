using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Sirloin.Users;

public interface IUserAppService : IApplicationService
{
    Task<SirloinUserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    
    Task<SirloinUserDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);
}