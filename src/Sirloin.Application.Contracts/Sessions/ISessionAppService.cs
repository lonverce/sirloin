using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Sirloin;

public interface ISessionAppService : IApplicationService
{
    Task<VerifyingSessionDto> CreateByAdminAsync(CreateSessionByAdminRequest request,
        CancellationToken cancellationToken = default);
    
    Task<VerifyingSessionDto> CreateByUserAsync(CreateSessionByUserRequest request,
        CancellationToken cancellationToken = default);

    Task<SessionVerifyResult> VerifyAsync(Guid sessionId, SessionVerifyRequest request,
        CancellationToken cancellationToken = default);
    
    Task<SessionDto> GetAsync(Guid sessionId, CancellationToken cancellationToken = default);
}