using System;
using System.Collections.Generic;
using System.Linq;
using Sirloin.Loreals;
using Volo.Abp;

namespace Sirloin.WorkSchedules.Steps;

public abstract class CommitStepState : StepState<LorealImportStepContext>
{
    protected Dictionary<string, IReadOnlyCollection<EmployeeArrangeItem>> BuildWorkShift(LorealImportStepContext context)
    {
        var preArrange = context.PreArrangementResponse ?? throw new InvalidOperationException("context.PreArrangementResponse is null");
        var workShift = new Dictionary<string, IReadOnlyCollection<EmployeeArrangeItem>>();
        var shiftItemDic = preArrange.WorkShift.ToDictionary(x => x.Id);
        var staffSchedules = context.ScheduleOfPersons;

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
}
