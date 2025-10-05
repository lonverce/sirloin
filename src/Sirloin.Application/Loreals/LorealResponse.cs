using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class LorealResponse
{
    [JsonPropertyName("d")] public required string Data { get; set; }
}