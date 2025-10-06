using System;
using System.IO;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Sirloin.EntityFrameworkCore;

[UsedImplicitly]
public class SirloinHttpApiHostMigrationsDbContextFactory : IDesignTimeDbContextFactory<SirloinHttpApiHostMigrationsDbContext>
{
    public SirloinHttpApiHostMigrationsDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        var connectionString = configuration.GetConnectionString("Sirloin");
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("No connection string configured.");
        }
        
        Console.WriteLine($"Using connection string: {connectionString}");
        var builder = new DbContextOptionsBuilder<SirloinHttpApiHostMigrationsDbContext>()
            .UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));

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
