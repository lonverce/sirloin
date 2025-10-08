using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Sirloin;

public interface IUserAppService : IApplicationService
{
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    
    Task<UserDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);
}