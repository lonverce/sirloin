using System.Text.Encodings.Web;
using Microsoft.Extensions.DependencyInjection;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Repositories;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.ValueConverters;
using Volo.Abp.Modularity;

namespace Sirloin.EntityFrameworkCore;

[DependsOn(
    typeof(SirloinDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class SirloinEntityFrameworkCoreModule : AbpModule
{
    static SirloinEntityFrameworkCoreModule()
    {
        // ABP 保存 ExtraProperties 时会再次序列化其中的员工名单 JSON 字符串。
        // 序列化选项在首次使用后会锁定，静态构造函数确保模块只配置一次。
        ExtraPropertiesValueConverter<Arrangement>.SerializeOptions.Encoder =
            JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    }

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
