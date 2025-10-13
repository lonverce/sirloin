using Sirloin.Loreals;
using System.Collections.Generic;

namespace Sirloin.WorkSchedules.Steps;

public class LorealImportStepContext
{
    public required string Account { get; set; }

    public int Year { get; set; }

    public int Month { get; set; }

    public required string StoreId { get; set; }

    public required string Brand { get; set; }

    public required IReadOnlyDictionary<string, StaffWorkScheduleDto> ScheduleOfPersons { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlyList<int>> OffDayOfPersons { get; init; }

    public required LorealClient Client { get; init; }

    public LorealStoreDto[]? AllStores { get; set; }

    public LorealStoreDto? Store { get; set; }

    public StoreArrangementResponse? StoreArrangement { get; set; }

    public int[]? PromotionDays { get; set; }

    public EmployeeOffDayResponse? OffDayResponse { get; set; }

    public PreArrangementResponse? PreArrangementResponse { get; set; }

    public CommitWorkShiftResponse? CommitWorkShiftResponse { get; set; }
}