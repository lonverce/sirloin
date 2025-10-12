using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Sirloin.WorkSchedules;

public static class StaffWorkScheduleDtoExtensions
{
    private static readonly ConditionalWeakTable<StaffWorkScheduleDto, List<int>> _table = [];

    public static IReadOnlyList<int> GetOffDayList(this StaffWorkScheduleDto dto)
    {
        if (_table.TryGetValue(dto, out var list))
        {
            return list;
        }

        list = dto.Items.Select((item, index) => item is null ? 0:index+1)
            .Where(day => day != 0)
            .ToList();
            
        _table.AddOrUpdate(dto, list);

        return list;
    }
}