namespace Sirloin.Loreals;

[Serializable]
public class LorealEmployeeDto
{
    [JsonPropertyName("employeeNo")] public required string Id { get; set; }

    [JsonPropertyName("employeeName")] public required string Name { get; set; }

    [JsonPropertyName("notInWork")] public bool NotInWork { get; set; }

    [JsonPropertyName("skcNotAllowWF")] public string SkcNotAllowWF { get; set; }

    public override string ToString()
    {
        return $"{Name}({Id})";
    }
}