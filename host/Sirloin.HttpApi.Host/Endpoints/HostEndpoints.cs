using System;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Sirloin.Endpoints;

internal static class HostEndpoints
{
    internal static void MapSirloinHost(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/", GetHome).AllowAnonymous().ExcludeFromDescription();
        endpoints.MapGet("/Home", GetHome).AllowAnonymous().ExcludeFromDescription();
        endpoints.MapGet("/Home/Index/{id?}", GetHome).AllowAnonymous().ExcludeFromDescription();
        endpoints.MapGet("/health", GetHealth).AllowAnonymous().ExcludeFromDescription();
    }

    private static IResult GetHome(HttpRequest request, IWebHostEnvironment environment) =>
        environment.IsDevelopment()
            ? TypedResults.Redirect(request.PathBase.Add(new PathString("/swagger")).ToString())
            : GetHealth(request);

    private static IResult GetHealth(HttpRequest request)
    {
        // 原 Controller 默认返回文本，Accept 明确选择 JSON 时返回 JSON 字符串。
        var accept = request.GetTypedHeaders().Accept;
        if (accept.Any(item => item.MediaType.Equals("*/*", StringComparison.Ordinal)))
        {
            return TypedResults.Text("Sirloin");
        }

        foreach (var item in accept.Where(item => item.Quality is null or > 0).OrderByDescending(item => item.Quality ?? 1))
        {
            var mediaType = item.MediaType;
            if (mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase) ||
                mediaType.Equals("text/json", StringComparison.OrdinalIgnoreCase))
            {
                return TypedResults.Json("Sirloin", contentType: $"{mediaType}; charset=utf-8");
            }

            if (mediaType.Equals("text/plain", StringComparison.OrdinalIgnoreCase) ||
                mediaType.Equals("text/*", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
        }

        return TypedResults.Text("Sirloin");
    }
}
