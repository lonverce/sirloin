using Localization.Resources.AbpUi;
using Sirloin.Localization;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Microsoft.Extensions.DependencyInjection;

namespace Sirloin;

[DependsOn(
    typeof(SirloinApplicationContractsModule),
    typeof(AbpAspNetCoreMvcModule))]
public class SirloinHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<IMvcBuilder>(mvcBuilder =>
        {
            mvcBuilder.AddApplicationPartIfNotExists(typeof(SirloinHttpApiModule).Assembly);
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Get<SirloinResource>()
                .AddBaseTypes(typeof(AbpUiResource));
        });
    }
}
