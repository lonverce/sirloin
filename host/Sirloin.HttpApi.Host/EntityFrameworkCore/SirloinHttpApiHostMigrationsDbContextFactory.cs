using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Sirloin.EntityFrameworkCore;

public class SirloinHttpApiHostMigrationsDbContextFactory : IDesignTimeDbContextFactory<SirloinHttpApiHostMigrationsDbContext>
{
    public SirloinHttpApiHostMigrationsDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        var connectionString = configuration.GetConnectionString("Sirloin");
        var builder = new DbContextOptionsBuilder<SirloinHttpApiHostMigrationsDbContext>()
            .UseMySql(ServerVersion.AutoDetect(connectionString));

        return new SirloinHttpApiHostMigrationsDbContext(builder.Options);
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false);

        return builder.Build();
    }
}
