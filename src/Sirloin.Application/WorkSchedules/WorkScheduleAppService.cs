using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Sirloin.Loreals;
using Sirloin.WorkSchedules.Steps;
using Volo.Abp;
using Volo.Abp.Users;

namespace Sirloin.WorkSchedules;

[UsedImplicitly]
public class WorkScheduleAppService : SirloinAppService, IWorkScheduleAppService
{
    private LoginStepState LoginStepState => LazyServiceProvider.LazyGetRequiredService<LoginStepState>();

    public async Task<UploadWorkScheduleResponse> UploadAsync(UploadWorkScheduleRequest request, CancellationToken cancellationToken = default)
    {
        var currentUserId = CurrentUser.GetId();
        var userInfo = await UserRepository.GetAsync(currentUserId, true, cancellationToken);
        var staffAccount = userInfo.StaffAccount;

        var context = new LorealImportStepContext
        {
            Account = staffAccount,
            Year = request.Year,
            Month = request.Month,
            Brand = request.Brand,
            StoreId = request.StoreId,
            Client  = new LorealClient(),
            ScheduleOfPersons = request.PersonalSchedules.ToDictionary(s => s.StaffId),
            OffDayOfPersons = request.PersonalSchedules.ToDictionary(s => s.StaffId, s => s.GetOffDayList()),
        };
        
        StepState<LorealImportStepContext> stepState = LoginStepState;
        
        while (stepState != StepState<LorealImportStepContext>.End)
        {
            stepState = await stepState.DoNextAsync(context, cancellationToken);
        }

        var commitResult = context.CommitWorkShiftResponse ?? throw new UserFriendlyException("由于未知原因，上传失败");

        return new UploadWorkScheduleResponse
        {
            StoreName = commitResult.StoreName,
            SaveCount = commitResult.SaveCount,
        };
    }
}