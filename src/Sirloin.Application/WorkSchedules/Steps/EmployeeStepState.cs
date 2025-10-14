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

public class EmployeeStepState(IServiceProvider serviceProvider, ILogger<EmployeeStepState> logger, LorealClient lorealClient) : StepState<LorealImportStepContext>
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var storeArrangement = context.StoreArrangement ?? throw new InvalidOperationException("context.StoreArrangement is null");

        var employees = storeArrangement.AllStaffs!;

        if (employees.Length == 0)
        {
            throw new BusinessException(SirloinErrorCodes.NoEmployeeInStore);
        }

        // 6. 检查排班表中的员工是否在门店员工列表中
        var missedStaffs = context.ScheduleOfPersons.Keys
            .Except(employees.Select(e => e.Id))
            .ToArray();
        
        if (missedStaffs.Length > 0)
        {
            var staffNames = string.Join(",", missedStaffs.Select(staffId => context.ScheduleOfPersons[staffId].StaffName));
            throw new BusinessException(SirloinErrorCodes.ArrangedStaffNotFoundInStore)
                .WithData("StaffNames", staffNames);
        }

        var inWorkList = new List<string>();
        var notInWorkList = new List<string>();

        foreach (var employee in employees)
        {
            if (context.ScheduleOfPersons.TryGetValue(employee.Id, out var staffWorkSchedule))
            {
                if(employee.Name != staffWorkSchedule.StaffName)
                {
                    throw new BusinessException(SirloinErrorCodes.ArrangedStaffNotFoundInStore)
                        .WithData("StaffNames", staffWorkSchedule.StaffName);
                }

                inWorkList.Add(employee.Id);
            }
            else
            {
                notInWorkList.Add(employee.Id);
            }
        }

        if (inWorkList.Count == 0)
        {
            throw new BusinessException(SirloinErrorCodes.NoPersonSchedule);
        }

        // 6. 提交参与排班的人员列表
        var promotionDays = await lorealClient.ArrangeEmployeesAsync(new EmployeeArrangementRequest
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

        context.PromotionDays = promotionDays;

        // 7.提交促销日配置, 并获取人员的休假配置
        var offDayResponse = await lorealClient.UpdatePromotionDayAsync(new UpdatePromotionDayRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = context.StoreId,
            BrandId = context.Brand,
            InWorkStaffs = [.. inWorkList],
            PromotionDayList = promotionDays
        }, token);

        context.OffDayResponse = offDayResponse;

        logger.LogInformation("已完成员工选择及促销日配置");

        return serviceProvider.GetRequiredService<OffDayStepState>();
    }
}