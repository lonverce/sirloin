using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.Loreals;

internal static class HttpJsonExtensions
{
    public static readonly JsonSerializerOptions DefaultSerializerOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static async Task<T?> ReadFromJsonAsync<T>(this HttpContent content,
        CancellationToken cancellationToken = default)
        where T : class
    {
        await using var jsonData = await content.ReadAsStreamAsync(cancellationToken);
        
        return await JsonSerializer.DeserializeAsync<T>(jsonData,
            DefaultSerializerOptions,
            cancellationToken: cancellationToken);
    }

    public static async Task<HttpResponseMessage> PostAsJsonAsync<T>(this HttpClient httpClient, string url, T data,
        JsonSerializerOptions serializerOptions,
        CancellationToken cancellationToken = default)
    {
        var msg = new HttpRequestMessage(HttpMethod.Post, url);
        msg.Headers.Accept.Add(MediaTypeWithQualityHeaderValue.Parse("application/json"));
        msg.Content = new StringContent(JsonSerializer.Serialize(data, serializerOptions), Encoding.UTF8,
            "application/json");
        return await httpClient.SendAsync(msg, cancellationToken);
    }
}