using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sirloin.Loreals;
using Volo.Abp;

namespace Sirloin.WorkSchedules.Steps;

public class StoreStepState(IServiceProvider serviceProvider, ILogger<StoreStepState> logger): StepState<LorealImportStepContext>
{
    public override async Task<StepState<LorealImportStepContext>> DoNextAsync(LorealImportStepContext context, CancellationToken token = default)
    {
        var allStore = context.AllStores ?? throw new InvalidOperationException("context.AllStores is null");

        var store = allStore.FirstOrDefault(s => s.Id == context.StoreId && s.Brand == context.Brand);
        
        if (store is null)
        {
            throw new BusinessException(SirloinErrorCodes.StoreNotFound);
        }

        context.Store = store;

        // 5. 确认排班门店
        var response = await context.Client.ArrangeStoreAsync(new StoreArrangementRequest
        {
            StaffId = context.Account,
            Year = context.Year,
            Month = context.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
        }, token);

        logger.LogInformation("已选择门店（{Store} - {Brand}）", store.Name, store.Brand);

        context.StoreArrangement = response;

        if (response.HasAdditionalStaff)
        {
            logger.LogWarning("触发新员工流程");
            context.OffDayResponse = response.NewStaffRestDay;
            return serviceProvider.GetRequiredService<AdditionalStepState>();
        }

        return serviceProvider.GetRequiredService<EmployeeStepState>();
    }
}