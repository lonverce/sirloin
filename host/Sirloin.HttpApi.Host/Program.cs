using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.SystemConsole.Themes;
using Sirloin;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    ConfigPaths.UseDevelopmentDirectory(builder.Environment.ContentRootPath);
}

Log.Logger = new LoggerConfiguration()
#if DEBUG
    .MinimumLevel.Debug()
#else
    .MinimumLevel.Information()
#endif
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Volo.Abp", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Async(c => c.File(ConfigPaths.LogFilePath, 
        fileSizeLimitBytes: 1024 * 1024 * 8, 
        rollingInterval: RollingInterval.Hour, 
        rollOnFileSizeLimit: true,
        retainedFileCountLimit: 72
        ))
    .WriteTo.Async(c => c.Console(theme: AnsiConsoleTheme.Code))
    .CreateLogger();

try
{
    Log.Information("Starting web host.");
    builder.Host.AddAppSettingsSecretsJson(path: ConfigPaths.SecertsPath, optional: true)
        .UseAutofac()
        .UseSerilog();
    await builder.AddApplicationAsync<SirloinHttpApiHostModule>();
    var app = builder.Build();
    await app.InitializeApplicationAsync();
    await app.RunAsync();
    return 0;
}
catch (Exception ex)
{
    if (ex is HostAbortedException)
    {
        throw;
    }

    Log.Fatal(ex, "Host terminated unexpectedly!");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}
