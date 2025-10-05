using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

public class LorealApiResult<T>
{
    [JsonPropertyName("err")] public int ErrorCode { get; set; }

    [JsonPropertyName("RtnMsg")] public string ReturnMessage { get; set; }

    [JsonPropertyName("Data")] public T Data { get; set; }
}

public class LorealStep2ApiResult : LorealApiResult<JsonDocument>
{
    [JsonPropertyName("bNeedAddWorkShift")]
    public bool? NeedAddWorkShift { get; set; }
}