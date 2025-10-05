using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class WorkShiftItemDto
{
    [JsonPropertyName("id")] public required string Id { get; set; }

    [JsonPropertyName("name")] public required string Name { get; set; }

    [JsonPropertyName("startTime")] public required string StartTime { get; set; }

    [JsonPropertyName("endTime")] public required string EndTime { get; set; }

    [JsonPropertyName("share")] public required string Share { get; set; }

    public override string ToString()
    {
        return $"{Name}({StartTime}-{EndTime}), {Id}";
    }
}