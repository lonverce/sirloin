using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class EmployeeArrangementDto
{
    [JsonPropertyName("employeeNo")] 
    public required string StaffId { get; set; }

    [JsonPropertyName("name")] 
    public required string StaffName { get; set; }

    [JsonPropertyName("value")]
    public required string ArrangeValues { get; set; }

    public List<EmployeeArrangeItem> ReadArrangeValues()
    {
        return ArrangeValues.Split('|').Select(seg =>
        {
            var arr = seg.Split(',').ToArray();
            return new EmployeeArrangeItem
            {
                Day = int.Parse(arr[0]),
                BaseId = arr[1],
                PreOverTime = string.Equals("0.0", arr[2]) ? null : float.Parse(arr[2]),
                OverTime = string.Equals("0.0", arr[3]) ? null : float.Parse(arr[3]),
            };
        }).ToList();
    }
}