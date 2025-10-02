using Volo.Abp.Modularity;

namespace Sirloin;

[DependsOn(
    typeof(SirloinDomainModule),
    typeof(SirloinTestBaseModule)
)]
public class SirloinDomainTestModule : AbpModule
{

}
