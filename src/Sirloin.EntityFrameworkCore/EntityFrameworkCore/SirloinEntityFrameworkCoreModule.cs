using Microsoft.Extensions.DependencyInjection;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Repositories;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace Sirloin.EntityFrameworkCore;

[DependsOn(
    typeof(SirloinDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SirloinEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SirloinDbContext>(options =>
        {
            options.AddRepository<SirloinAccount, SirloinAccountRepository>();
            options.AddRepository<SirloinUser, SirloinUserRepository>();
            options.AddRepository<SirloinSession, SirloinSessionRepository>();
            options.AddRepository<Arrangement, ArrangementRepository>();
        });
    }
}
