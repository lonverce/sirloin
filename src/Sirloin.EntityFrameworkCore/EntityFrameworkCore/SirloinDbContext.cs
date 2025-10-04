using Microsoft.EntityFrameworkCore;
using Sirloin.Accounts;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace Sirloin.EntityFrameworkCore;

[ConnectionStringName(SirloinDbProperties.ConnectionStringName)]
public class SirloinDbContext : AbpDbContext<SirloinDbContext>, ISirloinDbContext
{
    public DbSet<SirloinAccount> Accounts { get; set; }
    
    public DbSet<SirloinUser> Users { get; set; }
    
    public DbSet<SirloinSession> Sessions { get; set; }

    public SirloinDbContext(DbContextOptions<SirloinDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureSirloin();
    }
}
