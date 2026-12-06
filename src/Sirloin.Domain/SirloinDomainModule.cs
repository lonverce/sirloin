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
