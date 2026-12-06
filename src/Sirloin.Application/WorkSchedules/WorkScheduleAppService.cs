namespace Sirloin.WorkSchedules;

[UsedImplicitly]
public class WorkScheduleAppService(IUserAppService userAppService) : SirloinAppService, IWorkScheduleAppService
{
    private LoginStepState LoginStepState => LazyServiceProvider.LazyGetRequiredService<LoginStepState>();

    public async Task<UploadWorkScheduleResponse> UploadAsync(UploadWorkScheduleRequest request, CancellationToken cancellationToken = default)
    {
        // ���ֻ���ϴ�������Ű�
        var nextDay = Clock.Now.AddDays(1);

        // ֻ���ϴ����º����µ��Ű�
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
        var userInfo = await userAppService.GetAsync(currentUserId, cancellationToken);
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

        var commitResult = context.CommitWorkShiftResponse ?? throw new UserFriendlyException("����δ֪ԭ���ϴ�ʧ��", logLevel: Microsoft.Extensions.Logging.LogLevel.Error);

        return new UploadWorkScheduleResponse
        {
            UseStaffAccount = staffAccount,
            StoreName = commitResult.StoreName,
            SaveCount = commitResult.SaveCount,
        };
    }
}
