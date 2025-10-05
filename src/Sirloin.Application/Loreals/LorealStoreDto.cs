using System;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class LorealStoreDto
{
    [JsonPropertyName("storeNo")] public required string Id { get; set; }

    [JsonPropertyName("name")] public required string Name { get; set; }

    [JsonPropertyName("brandNo")] public required string Brand { get; set; }

    public override string ToString()
    {
        return $"{Brand}-{Name}";
    }
}