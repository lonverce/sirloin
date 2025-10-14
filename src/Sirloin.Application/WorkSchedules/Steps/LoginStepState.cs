using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sirloin.Loreals;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.WorkSchedules.Steps;

public class LoginStepState(IServiceProvider serviceProvider, ILogger<LoginStepState> logger, LorealClient lorealClient) : StepState<LorealImportStepContext>
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var account = context.Account;

        // 3. 登陆系统
        var stores = await lorealClient.LoginAsync(account, token);
        logger.LogInformation("登录到中智系统（{StaffAccount}）", account);
        context.AllStores = stores;

        return serviceProvider.GetRequiredService<StoreStepState>();
    }
}