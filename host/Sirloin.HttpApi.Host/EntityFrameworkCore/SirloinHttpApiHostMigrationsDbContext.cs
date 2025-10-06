using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace Sirloin.EntityFrameworkCore;

[ConnectionStringName(SirloinDbProperties.ConnectionStringName)]
public class SirloinHttpApiHostMigrationsDbContext(DbContextOptions<SirloinHttpApiHostMigrationsDbContext> options)
    : AbpDbContext<SirloinHttpApiHostMigrationsDbContext>(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigureSirloin();
    }
}
