using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sirloin.Loreals;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.WorkSchedules.Steps;

public class OffDayStepState(IServiceProvider serviceProvider, ILogger<OffDayStepState> logger) : StepState<LorealImportStepContext>
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var offDayResponse = context.OffDayResponse ?? throw new System.InvalidOperationException("context.OffDayResponse is null");
        var store = context.Store ?? throw new System.InvalidOperationException("context.Store is null");
        var promotionDays = context.PromotionDays ?? throw new System.InvalidOperationException("context.PromotionDays is null");

        var _staffs = offDayResponse.Employees;

        // 8.根据Excel中的数据, 提交人员休假配置
        var step5Req = _staffs.Select(emp =>
        {
            var empRestDayList = context.OffDayOfPersons[emp.Id]; // 一定存在!
            
            return new UpdateEmployeeOffDayItemRequest
            {
                Id = emp.Id,
                RestDays = [.. empRestDayList.Select(d => d.ToString())],
            };
        }).ToList();

        // 正常休假
        var restTimeResponse = await context.Client.UpdateEmployeeOffDayAsync(new UpdateEmployeeOffDayRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkStaffs = [.. _staffs.Select(s => s.Id)],
            Items = step5Req,
        }, token);

        logger.LogInformation("已完成员工休假配置的提交");

        // 调休假
        var preArrange = await context.Client.UpdateEmployeeRestTimeAsync(new UpdateEmployeeRestTimeRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkStaffs = [.. restTimeResponse.Employees.Select(dto => dto.StaffId)],
            PromotionDays = promotionDays,
            FreeDays = [.. restTimeResponse.Employees.Select(e => new Step6FreeDayDto()
            {
                StaffId = e.StaffId,
                Days = e.FreeDays
            })]
        }, token);

        context.PreArrangementResponse = preArrange;
        logger.LogInformation("已完成员工调休配置的提交");

        return serviceProvider.GetRequiredService<CommitWorkShiftStepState>();
    }
}