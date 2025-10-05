using Microsoft.EntityFrameworkCore;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace Sirloin.EntityFrameworkCore;

[ConnectionStringName(SirloinDbProperties.ConnectionStringName)]
public interface ISirloinDbContext : IEfCoreDbContext
{
    DbSet<SirloinAccount> Accounts { get; }
    
    DbSet<SirloinUser> Users { get; }
    
    DbSet<SirloinSession> Sessions { get; }
    
    DbSet<Arrangement> Arrangements { get; }
}
