using System;
using Sirloin.EntityFrameworkCore;
using Sirloin.Sessions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sirloin.Repositories;

public class SirloinSessionRepository(IDbContextProvider<ISirloinDbContext> dbContextProvider)
    : EfCoreRepository<ISirloinDbContext, SirloinSession, Guid>(dbContextProvider), ISirloinSessionRepository;