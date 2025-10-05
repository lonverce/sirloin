using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class EmployeeRestTimeResponse
{
    [JsonPropertyName("BAList")] 
    public required List<EmployeeRestTimeDto> Employees { get; set; }

    [JsonPropertyName("Calendar")] 
    public required string Calendar { get; set; }
}