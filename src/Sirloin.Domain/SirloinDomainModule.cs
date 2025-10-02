using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Sirloin;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(SirloinDomainSharedModule)
)]
public class SirloinDomainModule : AbpModule
{

}
