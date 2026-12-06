using System;
using System.IO;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Sirloin.Migrations;

namespace Sirloin.EntityFrameworkCore;

[UsedImplicitly]
public class SirloinHttpApiHostMigrationsDbContextFactory : IDesignTimeDbContextFactory<SirloinHttpApiHostMigrationsDbContext>
{
    public SirloinHttpApiHostMigrationsDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration(args);
        var connectionString = configuration.GetConnectionString("Sirloin");
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("No connection string configured.");
        }
        
        var builder = new DbContextOptionsBuilder<SirloinHttpApiHostMigrationsDbContext>()
            .UseMySQL(connectionString)
            .ReplaceService<IMigrationsAssembly, LegacyMySqlMigrationsAssembly>();

        return new SirloinHttpApiHostMigrationsDbContext(builder.Options);
    }

    private static IConfigurationRoot BuildConfiguration(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? "Production";
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .AddCommandLine(args);

        return builder.Build();
    }
}
