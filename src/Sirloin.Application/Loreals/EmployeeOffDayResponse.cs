namespace Sirloin.Loreals;

[Serializable]
public class EmployeeOffDayResponse
{
    [JsonPropertyName("workDay")] 
    public required Dictionary<string, List<string>> WorkDay { get; set; }

    [JsonPropertyName("BAList")] 
    public required EmployeeOffDayDto[] Employees { get; set; }

    [JsonPropertyName("Calendar")] 
    public required string Calendar { get; set; }
}