using Microsoft.Extensions.Logging;
using Sirloin.Loreals;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.WorkSchedules.Steps;

public class CommitWorkShiftStepState(ILogger<CommitWorkShiftStepState> logger, LorealClient lorealClient) : CommitStepState
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var store = context.Store ?? throw new InvalidOperationException("context.Store is null");

        // 9.根据Excel中的数据, 修改排班日历
        var workShift = BuildWorkShift(context);
        
        var response = await lorealClient.CommitWorkShiftAsync(new CommitWorkShiftRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkStaffs = [.. workShift.Keys],
            WorkShift = workShift,
            SubmitType = "1"
        }, token);

        context.CommitWorkShiftResponse = response;

        logger.LogInformation("已完成排班日历提交, {StoreName}第{SaveCount}次提交", response.StoreName, response.SaveCount);
        return End;
    }
}