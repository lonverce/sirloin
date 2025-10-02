using Volo.Abp.Modularity;

namespace Sirloin;

[DependsOn(
    typeof(SirloinApplicationModule),
    typeof(SirloinDomainTestModule)
    )]
public class SirloinApplicationTestModule : AbpModule
{

}
