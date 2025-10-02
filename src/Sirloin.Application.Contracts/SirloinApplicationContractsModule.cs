using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Sirloin;

[DependsOn(
    typeof(SirloinDomainSharedModule),
    typeof(AbpDddApplicationContractsModule)
    )]
public class SirloinApplicationContractsModule : AbpModule
{
}
