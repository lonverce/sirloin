using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Sirloin.Loreals;

[Serializable]
public class CommitWorkShiftResponse
{
    [JsonPropertyName("storeName")] public required string StoreName { get; set; }

    [JsonPropertyName("SaveCount")] public int SaveCount { get; set; }

    [JsonPropertyName("TotalDays")] public int TotalDays { get; set; }

    [JsonPropertyName("BAList")] public required WorkShiftStaffDto[] BAList { get; set; }

    [JsonPropertyName("BAData")] public required Dictionary<string, JsonDocument> BAData { get; set; }

    [JsonIgnore] private readonly Dictionary<string, BADataDto> _cache = new Dictionary<string, BADataDto>();

    public BADataDto ReadBAData(string staffId)
    {
        if (_cache.TryGetValue(staffId, out var cacheData))
        {
            return cacheData;
        }

        var json = BAData[staffId];
        cacheData = json.Deserialize<BADataDto>()!;

        foreach (var item in json.RootElement.EnumerateObject())
        {
            if (!Regex.IsMatch(item.Name, @"^Day\d+$"))
            {
                continue;
            }

            var day = int.Parse(item.Name.Substring(3));
            cacheData.DayList[day] = item.Value.Deserialize<DayWorkShiftDto>();
        }

        _cache.Add(staffId, cacheData);
        return cacheData;
    }
}