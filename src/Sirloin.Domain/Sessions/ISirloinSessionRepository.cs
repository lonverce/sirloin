using System;
using Volo.Abp.Domain.Repositories;

namespace Sirloin.Sessions;

public interface ISirloinSessionRepository : IBasicRepository<SirloinSession, Guid>
{
    
}