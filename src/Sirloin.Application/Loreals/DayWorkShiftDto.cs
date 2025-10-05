using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class DayWorkShiftDto
{
    [JsonPropertyName("workShiftName")] public required string Name { get; set; }

    [JsonPropertyName("workShiftHour")] public required string Hour { get; set; }

    [JsonPropertyName("noWorkShift")] public bool NoWorkShift { get; set; }
}