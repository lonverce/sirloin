using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sirloin.Arrangements;
using Sirloin.Loreals;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;

namespace Sirloin.WorkSchedules.Steps;

public class EmployeeStepState(IServiceProvider serviceProvider, ILogger<EmployeeStepState> logger) : StepState<LorealImportStepContext>
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var storeArrangement = context.StoreArrangement ?? throw new InvalidOperationException("context.StoreArrangement is null");

        var employees = storeArrangement.AllStaffs!;

        if (employees.Length == 0)
        {
            throw new UserFriendlyException("该门店没有可选员工");
        }

        var missedStaffs = context.ScheduleOfPersons.Keys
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
            if (context.ScheduleOfPersons.ContainsKey(employee.Id))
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
        var promotionDays = await context.Client.ArrangeEmployeesAsync(new EmployeeArrangementRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = context.StoreId,
            BrandId = context.Brand,
            InWorkList = [.. inWorkList],
            NotInWorkList = [.. notInWorkList],
        }, token);

        logger.LogInformation("已选择 {Count} 名员工参与排班", inWorkList.Count);

        if (promotionDays.Length == 0)
        {
            throw new UserFriendlyException("促销日数据异常");
        }

        var pList = LorealHelper.GetPList(promotionDays, context.Month);
        context.PromotionDays = pList;

        // 7.提交促销日配置, 并获取人员的休假配置
        var offDayResponse = await context.Client.UpdatePromotionDayAsync(new UpdatePromotionDayRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = context.StoreId,
            BrandId = context.Brand,
            InWorkStaffs = [.. inWorkList],
            DayList = pList
        }, token);
        context.OffDayResponse = offDayResponse;

        logger.LogInformation("已完成员工选择及促销日配置");

        return serviceProvider.GetRequiredService<OffDayStepState>();
    }
}