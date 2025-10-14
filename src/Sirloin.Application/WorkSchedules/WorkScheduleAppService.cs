using JetBrains.Annotations;
using Sirloin.WorkSchedules.Steps;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Users;

namespace Sirloin.WorkSchedules;

[UsedImplicitly]
public class WorkScheduleAppService : SirloinAppService, IWorkScheduleAppService
{
    private LoginStepState LoginStepState => LazyServiceProvider.LazyGetRequiredService<LoginStepState>();

    public async Task<UploadWorkScheduleResponse> UploadAsync(UploadWorkScheduleRequest request, CancellationToken cancellationToken = default)
    {
        // 最快只能上传明天的排班
        var nextDay = Clock.Now.AddDays(1);

        // 只能上传当月和下月的排班
        var baseMonth = new DateTime(nextDay.Year, nextDay.Month, 1);
        var nextBaseMonth = baseMonth.AddMonths(1);

        if (!(request.Year == baseMonth.Year && request.Month == baseMonth.Month) && !(request.Year == nextBaseMonth.Year && request.Month == nextBaseMonth.Month))
        {
            throw new BusinessException(SirloinErrorCodes.InvalidUploadDate);
        }

        if (request.PersonalSchedules.Count == 0)
        {
            throw new BusinessException(SirloinErrorCodes.NoPersonSchedule);
        }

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
            ScheduleOfPersons = request.PersonalSchedules.ToDictionary(s => s.StaffId),
            OffDayOfPersons = request.PersonalSchedules.ToDictionary(s => s.StaffId, s => s.GetOffDayList()),
        };
        
        StepState<LorealImportStepContext> stepState = LoginStepState;

        while (stepState != StepState<LorealImportStepContext>.End)
        {
            stepState = await stepState.DoNextAsync(context, cancellationToken);
        }

        var commitResult = context.CommitWorkShiftResponse ?? throw new UserFriendlyException("由于未知原因，上传失败", logLevel: Microsoft.Extensions.Logging.LogLevel.Error);

        return new UploadWorkScheduleResponse
        {
            UseStaffAccount = staffAccount,
            StoreName = commitResult.StoreName,
            SaveCount = commitResult.SaveCount,
        };
    }
}