using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class BADataDto
{
    [JsonIgnore] public DayWorkShiftDto?[] DayList { get; } = new DayWorkShiftDto[32];

    public float? TotalWorkHour { get; set; }

    public float? MaxMonthWorkHour { get; set; }

    public float? MonthAddHour { get; set; }

    public float? MaxMonthAddHour { get; set; }

    public float? AddLeave { get; set; }
}