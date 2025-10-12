using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Sirloin.Loreals;
using Sirloin.WorkSchedules.Steps;
using Volo.Abp.Users;

namespace Sirloin.WorkSchedules;

[UsedImplicitly]
public class WorkScheduleAppService : SirloinAppService, IWorkScheduleAppService
{
    public async Task UploadAsync(UploadWorkScheduleRequest request, CancellationToken cancellationToken = default)
    {
        var currentUserId = CurrentUser.GetId();
        var userInfo = await UserRepository.GetAsync(currentUserId, true, cancellationToken);
        var staffAccount = userInfo.StaffAccount;
        
        var clt = new LorealClient();
        
        StepState stepState = new LoginStepState(new LorealImportRequest
        {
            Account = staffAccount,
            Year = request.Year,
            Month = request.Month,
            Brand = request.Brand,
            StoreId = request.StoreId
        }, clt, request.PersonalSchedules);
        
        while (stepState != StepState.End)
        {
            stepState = await stepState.DoNextAsync(cancellationToken);
        }
    }
}