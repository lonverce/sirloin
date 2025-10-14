using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sirloin.Loreals;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.WorkSchedules.Steps;

public class OffDayStepState(IServiceProvider serviceProvider, ILogger<OffDayStepState> logger, LorealClient lorealClient) : StepState<LorealImportStepContext>
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var store = context.Store ?? throw new InvalidOperationException("context.Store is null");
        var promotionDays = context.PromotionDays ?? throw new InvalidOperationException("context.PromotionDays is null");

        // 正常休假
        var restTimeResponse = await lorealClient.UpdateEmployeeOffDayAsync(new UpdateEmployeeOffDayRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
            InWorkStaffs = [.. context.OffDayOfPersons.Keys],
            Items = [.. context.OffDayOfPersons.Select(pair => 
                new UpdateEmployeeOffDayItemRequest() {
                    Id = pair.Key, 
                    RestDays = [.. pair.Value.Select(d => d.ToString())]
                })
            ],
        }, token);

        logger.LogInformation("已完成员工休假配置的提交");

        // 调休假
        var preArrange = await lorealClient.UpdateEmployeeRestTimeAsync(new UpdateEmployeeRestTimeRequest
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