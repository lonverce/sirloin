using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sirloin.Arrangements;
using Sirloin.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sirloin.Repositories;

public class ArrangementRepository : EfCoreRepository<ISirloinDbContext, Arrangement, Guid>, IArrangementRepository
{
    public ArrangementRepository(IDbContextProvider<ISirloinDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<Arrangement>> WithDetailsAsync()
    {
        return (await GetQueryableAsync())
            .Include(arr => arr.BaseItems)
            .Include(arr => arr.OffItems)
            .Include(arr => arr.MapItems)
            .ThenInclude(mapItem => mapItem.BaseItem);
    }
}