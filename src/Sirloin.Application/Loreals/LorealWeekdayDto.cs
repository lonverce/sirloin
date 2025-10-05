using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class LorealWeekdayDto
{
    [JsonPropertyName("year")] public int Year { get; set; }

    [JsonPropertyName("month")] public int Month { get; set; }

    [JsonPropertyName("selectOn")] public bool SelectOn { get; set; }

    [JsonPropertyName("selected")] public bool Selected { get; set; }
}