using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sirloin.Loreals;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.WorkSchedules.Steps;

public class CommitAdditionalWorkShiftStepState(IServiceProvider serviceProvider, ILogger<CommitAdditionalWorkShiftStepState> logger, LorealClient lorealClient) : CommitStepState
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var store = context.Store ?? throw new InvalidOperationException("context.Store is null");

        // 9.根据Excel中的数据, 修改排班日历
        var workShift = BuildWorkShift(context);

        await lorealClient.CommitWorkShiftAsync(new CommitWorkShiftRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkStaffs = [.. workShift.Keys],
            WorkShift = workShift,
            SubmitType = "2"
        }, token);

        logger.LogInformation("已完成新员工的排班提交");
        return serviceProvider.GetRequiredService<StoreStepState>();
    }
}