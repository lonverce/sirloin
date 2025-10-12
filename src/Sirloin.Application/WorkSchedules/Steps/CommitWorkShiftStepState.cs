using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Loreals;
using Volo.Abp;

namespace Sirloin.WorkSchedules.Steps;

public class CommitWorkShiftStepState(
    LorealImportRequest options,
    LorealClient client,
    List<StaffWorkScheduleDto> calendar,
    LorealStoreDto store,
    PreArrangementResponse preArrange)
    : StepState(options, client)
{
    protected readonly List<StaffWorkScheduleDto> Calendar = calendar;
    protected readonly LorealStoreDto CurrentStore = store;

    protected Dictionary<string, IReadOnlyCollection<EmployeeArrangeItem>> BuildWorkShift()
    {
        var workShift = new Dictionary<string, IReadOnlyCollection<EmployeeArrangeItem>>();
        var shiftItemDic = preArrange.WorkShift.ToDictionary(x => x.Id);
        var staffSchedules = Calendar.ToDictionary(s => s.StaffId);

        foreach (var staffArrangement in preArrange.StaffArrangements)
        {
            var staffName = staffArrangement.StaffName;
            var staffId = staffArrangement.StaffId;

            var day = 0;
            var arrList = new List<EmployeeArrangeItem>();

            foreach (var config in staffSchedules[staffId].Items)
            {
                day++;

                if (config == null)
                {
                    continue;
                }

                if (!shiftItemDic.TryGetValue(config.BaseItemId, out var baseItem))
                {
                    throw new UserFriendlyException($"此门店的基本系统班次已变更，请重新同步门店数据");
                }

                var newItem = new EmployeeArrangeItem
                {
                    Day = day,
                    BaseId = baseItem.Id,
                    PreOverTime = config.PreOt,
                    OverTime = config.PostOt,
                };

                arrList.Add(newItem);
            }

            workShift.Add(staffId, arrList);
        }

        return workShift;
    }

    public override async Task<StepState> DoNextAsync(CancellationToken token = default)
    {
        // 9.根据Excel中的数据, 修改排班日历
        var workShift = BuildWorkShift();
        
        var response = await Client.CommitWorkShiftAsync(new CommitWorkShiftRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = CurrentStore.Id,
            BrandId = CurrentStore.Brand,
            InWorkStaffs = workShift.Keys.ToArray(),
            WorkShift = workShift,
            SubmitType = "1"
        }, token);
        return End;
    }
}