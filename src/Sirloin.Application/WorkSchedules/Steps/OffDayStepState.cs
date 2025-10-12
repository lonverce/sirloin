using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Loreals;

namespace Sirloin.WorkSchedules.Steps;

public class OffDayStepState(
    LorealImportRequest options,
    LorealClient client,
    List<StaffWorkScheduleDto> schedule,
    LorealStoreDto store,
    EmployeeOffDayResponse oldOffDay,
    int[] promotionDays)
    : StepState(options, client)
{
    private readonly EmployeeOffDayDto[] _staffs = oldOffDay.Employees;

    public override async Task<StepState> DoNextAsync(CancellationToken token = default)
    {
        // 8.根据Excel中的数据, 提交人员休假配置
        var step5Req = _staffs.Select(emp =>
        {
            var empRestDayList = schedule.First(s => s.StaffId == emp.Id).GetOffDayList(); // 一定存在!
            
            return new UpdateEmployeeOffDayItemRequest
            {
                Id = emp.Id,
                RestDays = empRestDayList.Select(d => d.ToString()).ToList(),
            };
        }).ToList();

        // 正常休假
        var restTimeResponse = await Client.UpdateEmployeeOffDayAsync(new UpdateEmployeeOffDayRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkStaffs = _staffs.Select(s => s.Id).ToArray(),
            Items = step5Req,
        }, token);

        // 调休假
        var preArrange = await Client.UpdateEmployeeRestTimeAsync(new UpdateEmployeeRestTimeRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkStaffs = restTimeResponse.Employees.Select(dto => dto.StaffId).ToArray(),
            PromotionDays = promotionDays,
            FreeDays = restTimeResponse.Employees.Select(e => new Step6FreeDayDto()
            {
                StaffId = e.StaffId,
                Days = e.FreeDays
            }).ToArray()
        }, token);

        return new CommitWorkShiftStepState(Options, Client, schedule, store, preArrange);
    }
}