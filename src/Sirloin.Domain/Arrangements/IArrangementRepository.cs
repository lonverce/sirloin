using System;
using Volo.Abp.Domain.Repositories;

namespace Sirloin.Arrangements;

public interface IArrangementRepository : IRepository<Arrangement, Guid>
{
    
}