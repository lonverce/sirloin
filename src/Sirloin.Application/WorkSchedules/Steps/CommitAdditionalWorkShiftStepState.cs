using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Loreals;

namespace Sirloin.WorkSchedules.Steps;

public class CommitAdditionalWorkShiftStepState(
    LorealImportRequest options,
    LorealClient client,
    List<StaffWorkScheduleDto> calendar,
    LorealStoreDto store,
    PreArrangementResponse preArrange)
    : CommitWorkShiftStepState(options, client, calendar, store, preArrange)
{
    public override async Task<StepState> DoNextAsync(CancellationToken token = default)
    {
        // 9.根据Excel中的数据, 修改排班日历
        var workShift = BuildWorkShift();

        await Client.CommitWorkShiftAsync(new CommitWorkShiftRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = CurrentStore.Id,
            BrandId = CurrentStore.Brand,
            InWorkStaffs = workShift.Keys.ToArray(),
            WorkShift = workShift,
            SubmitType = "2"
        }, token);

        return new StoreStepState(Options, new LorealClient(), Calendar, [CurrentStore]);
    }
}