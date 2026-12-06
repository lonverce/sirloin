namespace Sirloin.Loreals;

[Serializable]
public class LorealResponse
{
    [JsonPropertyName("d")] public required string Data { get; set; }
}