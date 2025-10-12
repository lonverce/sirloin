using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Arrangements;
using Sirloin.Loreals;
using Volo.Abp;

namespace Sirloin.WorkSchedules.Steps;

public class EmployeeStepState(
    LorealImportRequest options,
    LorealClient client,
    List<StaffWorkScheduleDto> schedule,
    LorealStoreDto store,
    LorealEmployeeDto[] employees)
    : StepState(options, client)
{
    public override async Task<StepState> DoNextAsync(CancellationToken token = default)
    {
        if (employees.Length == 0)
        {
            throw new UserFriendlyException("该门店没有可选员工");
        }

        var missedStaffs = schedule
            .Select(s => s.StaffId)
            .Except(employees.Select(e => e.Id))
            .ToArray();
        
        if (missedStaffs.Length > 0)
        {
            throw new UserFriendlyException("系统发现提交的排班数据中有部分员工已不在此门店，请重新同步门店数据");
        }

        var inWorkList = new List<string>();
        var notInWorkList = new List<string>();

        foreach (var employee in employees)
        {
            if (schedule.Any(s => s.StaffId == employee.Id))
            {
                inWorkList.Add(employee.Id);
            }
            else
            {
                notInWorkList.Add(employee.Id);
            }
        }

        if (inWorkList.Count == 0)
        {
            throw new UserFriendlyException("没有任何参与排班的员工");
        }

        // 6. 提交参与排班的人员列表
        var promotionDays = await Client.ArrangeEmployeesAsync(new EmployeeArrangementRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkList = inWorkList.ToArray(),
            NotInWorkList = notInWorkList.ToArray(),
        }, token);

        if (!promotionDays.Any())
        {
            throw new UserFriendlyException("促销日数据异常");
        }

        var pList = LorealHelper.GetPList(promotionDays, Options.Month);

        // 7.提交促销日配置, 并获取人员的休假配置
        var offDayResponse = await Client.UpdatePromotionDayAsync(new UpdatePromotionDayRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkStaffs = inWorkList.ToArray(),
            DayList = pList
        }, token);

        return new OffDayStepState(Options, Client, schedule, store, offDayResponse, pList);
    }
}