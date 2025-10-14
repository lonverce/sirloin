using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;

namespace Sirloin.Loreals
{
    public static class LorealResponseHelper
    {
        public static async Task<TApiResult> ReadLorealApiResultAsync<TData, TApiResult>(this HttpContent content,
            CancellationToken cancellation = default)
            where TData : class
            where TApiResult : LorealApiResult<TData>
        {
            var result = await content.ReadFromJsonAsync<LorealResponse>(cancellationToken: cancellation);
            if (result == null)
            {
                throw new LorealException("result is null");
            }

            var r = JsonSerializer.Deserialize<TApiResult>(result.Data) ??
                    throw new LorealException("LorealResponse.Data is null.");
            if (r == null)
            {
                throw new LorealException("LorealApiResult is null.");
            }

            if (r.ErrorCode != 0)
            {
                throw new UserFriendlyException(r.ReturnMessage, code: SirloinErrorCodes.LorealApiError, details: $"上游错误码：{r.ErrorCode}");
            }

            return r;
        }

        public static async Task<T> ReadLorealResponseWithStringDataAsync<T>(this HttpContent content,
            CancellationToken cancellation = default)
        {
            var result = await content.ReadFromJsonAsync<LorealResponse>(cancellationToken: cancellation);
            if (result == null)
            {
                throw new LorealException("result is null");
            }

            var r = JsonSerializer.Deserialize<LorealApiResult<string>>(result.Data) ??
                    throw new LorealException("LorealResponse.Data is null.");
            return EnsureSuccess<T>(r);
        }

        public static async Task<T> ReadLorealResponseWithJsonDataAsync<T>(this HttpContent content,
            CancellationToken cancellation = default)
        {
            var result = await content.ReadFromJsonAsync<LorealResponse>(cancellationToken: cancellation);
            if (result == null)
            {
                throw new LorealException("result is null");
            }

            var r = JsonSerializer.Deserialize<LorealApiResult<JsonDocument>>(result.Data);
            return EnsureSuccess2<T>(r);
        }

        private static T EnsureSuccess<T>(LorealApiResult<string>? r)
        {
            if (r == null)
            {
                throw new LorealException("LorealApiResult is null.");
            }

            if (r.ErrorCode != 0)
            {
                throw new UserFriendlyException(r.ReturnMessage, code: SirloinErrorCodes.LorealApiError, details: $"上游错误码：{r.ErrorCode}");
            }

            var rawData = r.Data ?? throw new LorealException("LorealApiResult.Data is null.");

            return JsonSerializer.Deserialize<T>(rawData) ?? throw new LorealException("LorealApiResult.Data is null.");
        }

        private static T EnsureSuccess2<T>(LorealApiResult<JsonDocument>? r)
        {
            if (r == null)
            {
                throw new LorealException("LorealApiResult is null.");
            }

            if (r.ErrorCode != 0)
            {
                throw new UserFriendlyException(r.ReturnMessage, code: SirloinErrorCodes.LorealApiError, details: $"上游错误码：{r.ErrorCode}");
            }

            var rawData = r.Data ?? throw new LorealException("LorealApiResult.Data is null.");
            return rawData.Deserialize<T>() ?? throw new LorealException("LorealApiResult.Data is null.");
        }
    }
}