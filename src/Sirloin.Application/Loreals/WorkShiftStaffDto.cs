using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class WorkShiftStaffDto
{
    [JsonPropertyName("empNo")] public required string StaffId { get; set; }
    [JsonPropertyName("name")] public required string StaffName { get; set; }
}