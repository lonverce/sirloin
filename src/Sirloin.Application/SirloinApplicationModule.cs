using Microsoft.Extensions.DependencyInjection;
using Sirloin.Sessions;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.Application;
using Sirloin.Loreals;

namespace Sirloin;

[DependsOn(
    typeof(SirloinDomainModule),
    typeof(SirloinApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpMapperlyModule)
    )]
public class SirloinApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMapperlyObjectMapper<SirloinApplicationModule>();

        Configure<SessionOptions>(options =>
        {
            options.SessionExpirationInMinutes = SirloinSessionConst.DefaultExpirationMinutes;
            options.MaxRetryCount = SirloinSessionConst.DefaultMaxRetryCount;
            options.VerificationExpirationInMinutes = SirloinSessionConst.DefaultVerificationExpirationInMinutes;
        });

        context.Services.AddSingleton<LorealClient>();
    }
}
