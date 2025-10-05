using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class EmployeeOffDayDto
{
    [JsonPropertyName("id")] public required string Id { get; set; }

    [JsonPropertyName("name")] public required string Name { get; set; }

    [JsonPropertyName("restWeek")] public required string RestWeek { get; set; }

    [JsonPropertyName("restDays")] public required string RestDay { get; set; }

    [JsonPropertyName("fixedWeekText")] public required string FixedWeekText { get; set; }

    [JsonPropertyName("floatDayText")] public required string FloatDayText { get; set; }
}