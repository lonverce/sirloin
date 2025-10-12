using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Loreals;
using Volo.Abp;

namespace Sirloin.WorkSchedules.Steps;

public class AdditionalStepState(
    LorealImportRequest options,
    LorealClient client,
    List<StaffWorkScheduleDto> schedule,
    LorealStoreDto store,
    EmployeeOffDayResponse offDayResponse)
    : StepState(options, client)
{
    public override async Task<StepState> DoNextAsync(CancellationToken token = default)
    {
        var dic = new Dictionary<string, string[]>();
        // 8.根据Excel中的数据, 提交人员休假配置

        foreach (var employee in offDayResponse.Employees)
        {
            var personalSchedule = schedule.FirstOrDefault(s => s.StaffId == employee.Id);
            
            if (personalSchedule is null)
            {
                throw new UserFriendlyException($"系统显示有新员工'{employee.Name}'需要补录, 但导入排班表中未找到该员工的数据");
            }

            dic[employee.Id] = personalSchedule.GetOffDayList().Select(d => d.ToString()).ToArray();
        }

        var response = await Client.AddStep1CommitAsync(new AddStep1CommitRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            Data = dic
        }, token);

        var preArrangement = await Client.AddStep2CommitAsync(new AddStep2CommitRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            Employees = response.Employees.Select(dto => dto.StaffId).ToList(),
        }, token);

        return new CommitAdditionalWorkShiftStepState(Options, Client, schedule, store, preArrangement);
    }
}