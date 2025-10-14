using System.Collections.Generic;
using System.Linq;

namespace Sirloin.WorkSchedules;

public static class StaffWorkScheduleDtoExtensions
{
    public static IReadOnlyList<int> GetOffDayList(this StaffWorkScheduleDto dto)
    {
        return [.. dto.Items.Select((item, index) => item is not null ? 0 : index + 1).Where(day => day != 0)];
    }
}