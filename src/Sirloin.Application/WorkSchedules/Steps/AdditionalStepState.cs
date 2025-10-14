using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sirloin.Loreals;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;

namespace Sirloin.WorkSchedules.Steps;

public class AdditionalStepState(IServiceProvider serviceProvider, ILogger<AdditionalStepState> logger, LorealClient lorealClient) : StepState<LorealImportStepContext>
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var store = context.Store ?? throw new InvalidOperationException("context.Store is null");
        var offDayResponse = context.OffDayResponse ?? throw new InvalidOperationException("context.OffDayResponse is null");

        var dic = new Dictionary<string, string[]>();

        // 提交新增人员休假配置
        foreach (var employee in offDayResponse.Employees)
        {
            if (!context.OffDayOfPersons.TryGetValue(employee.Id, out var personalOffDayList))
            {
                throw new UserFriendlyException($"系统显示有新员工'{employee.Name}'需要补录, 但导入排班表中未找到该员工的数据");
            }

            dic[employee.Id] = [.. personalOffDayList.Select(d => d.ToString())];
        }

        var response = await lorealClient.AddStep1CommitAsync(new AddStep1CommitRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            Data = dic
        }, token);

        var preArrangement = await lorealClient.AddStep2CommitAsync(new AddStep2CommitRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            Employees = response.Employees.Select(dto => dto.StaffId).ToList(),
        }, token);

        context.PreArrangementResponse = preArrangement;
        logger.LogInformation("已完成新员工补录");
        return serviceProvider.GetRequiredService<CommitAdditionalWorkShiftStepState>();
    }
}