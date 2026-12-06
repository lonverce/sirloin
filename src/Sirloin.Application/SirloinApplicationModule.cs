using Volo.Abp.Caching;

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
        context.Services.AddEntityCache<SirloinApplicationModule, SirloinAccount, SirloinAccountCacheItem, Guid>();
        context.Services.AddEntityCache<SirloinApplicationModule, SirloinUser, SirloinUserCacheItem, Guid>();
        context.Services.AddEntityCache<SirloinApplicationModule, SirloinSession, SirloinSessionCacheItem, Guid>();
        context.Services.AddEntityCache<SirloinApplicationModule, Arrangement, ArrangementCacheItem, Guid>();

        // ABP 在开发环境默认抛出缓存异常。让各环境的实体查询在缓存不可用时都能回源。
        Configure<AbpDistributedCacheOptions>(options => options.HideErrors = true);

        Configure<SessionOptions>(options =>
        {
            options.SessionExpirationInMinutes = SirloinSessionConst.DefaultExpirationMinutes;
            options.MaxRetryCount = SirloinSessionConst.DefaultMaxRetryCount;
            options.VerificationExpirationInMinutes = SirloinSessionConst.DefaultVerificationExpirationInMinutes;
        });

        context.Services.AddSingleton<LorealClient>();
    }
}
