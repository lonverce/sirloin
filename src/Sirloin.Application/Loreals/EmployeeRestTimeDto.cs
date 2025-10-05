using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class EmployeeRestTimeDto
{
    [JsonPropertyName("employeeNo")] public required string StaffId { get; set; }

    [JsonPropertyName("name")] public required string StaffName { get; set; }

    [JsonPropertyName("restTime")] public int RestTime { get; set; }

    [JsonPropertyName("FreeDays")] public required string FreeDays { get; set; }
}