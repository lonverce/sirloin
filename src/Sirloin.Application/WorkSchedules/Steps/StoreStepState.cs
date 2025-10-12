using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sirloin.Loreals;
using Volo.Abp;

namespace Sirloin.WorkSchedules.Steps;

public class StoreStepState(
    LorealImportRequest options,
    LorealClient client,
    List<StaffWorkScheduleDto> schedule,
    LorealStoreDto[] stores)
    : StepState(options, client)
{
    public override async Task<StepState> DoNextAsync(CancellationToken token = default)
    {
        var store = stores.FirstOrDefault(s => s.Id == Options.StoreId && s.Brand == Options.Brand);
        
        if (store is null)
        {
            throw new BusinessException(SirloinErrorCodes.StoreNotFound);
        }

        // 5. 确认排班门店
        var response = await Client.ArrangeStoreAsync(new StoreArrangementRequest
        {
            StaffId = Options.Account,
            Year = Options.Year,
            Month = Options.Month,
            StoreId = store.Id,
            BrandId = store.Brand,
        }, token);

        if (response.HasAdditionalStaff)
        {
            return new AdditionalStepState(Options, Client, schedule, store, response.NewStaffRestDay!);
        }

        return new EmployeeStepState(Options, Client, schedule, store, response.AllStaffs!);
    }
}