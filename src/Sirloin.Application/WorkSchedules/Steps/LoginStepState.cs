using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Loreals;

namespace Sirloin.WorkSchedules.Steps;

public class LoginStepState(LorealImportRequest options, LorealClient client, List<StaffWorkScheduleDto> schedule)
    : StepState(options, client)
{
    public override async Task<StepState> DoNextAsync(CancellationToken token = default)
    {
        var account = Options.Account;

        // 3. 登陆系统
        var stores = await Client.LoginAsync(account, token);
        return new StoreStepState(Options, Client, schedule, stores);
    }
}