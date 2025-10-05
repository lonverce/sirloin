using Sirloin.Core;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Sirloin;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(SirloinDomainSharedModule)
)]
public class SirloinDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpDataFilterOptions>(options =>
        {
            options.DefaultStates[typeof(IIsSirloinUserResource)] = new DataFilterState(isEnabled: true);
        });
    }
}
