using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Sirloin.Sessions;

public interface ISessionAppService : IApplicationService
{
    Task<SirloinVerifyingSessionDto> CreateByAdminAsync(CreateSessionByAdminRequest request,
        CancellationToken cancellationToken = default);
    
    Task<SirloinVerifyingSessionDto> CreateByEmailAsync(CreateSessionByEmailRequest request,
        CancellationToken cancellationToken = default);

    Task<SirloinSessionVerifyResult> VerifyAsync(Guid sessionId, SessionVerifyRequest request,
        CancellationToken cancellationToken = default);
    
    Task<SirloinSessionDto> GetAsync(Guid sessionId, CancellationToken cancellationToken = default);
}