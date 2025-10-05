using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class PreArrangementResponse
{
    [JsonPropertyName("Calendar")] 
    public required string Calendar { get; set; }

    [JsonPropertyName("WorkShift")] 
    public required WorkShiftItemDto[] WorkShift { get; set; }

    /// <summary>
    /// id -> ["day"]
    /// </summary>
    [JsonPropertyName("restDays")]
    public required Dictionary<string, string[]> RestDays { get; set; }

    /// <summary>
    /// id -> ["day"]
    /// </summary>
    [JsonPropertyName("workDay")]
    public required Dictionary<string, string[]> WorkDay { get; set; }

    [JsonPropertyName("BAList")] 
    public required EmployeeArrangementDto[] StaffArrangements { get; set; }
}