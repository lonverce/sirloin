using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.AntiForgery;
using Volo.Abp.Authorization;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using Volo.Abp.Validation;

namespace Sirloin.Endpoints;

internal sealed class SirloinApiMiddleware(
    RequestDelegate next,
    ILogger<SirloinApiMiddleware> logger,
    IOptions<AbpAntiForgeryOptions> antiForgeryOptions)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<SirloinApiEndpointMetadata>() is null)
        {
            await next(context);
            return;
        }

        // MVC 接受 text/json。保留媒体类型参数，以便 Minimal API 按原字符集读取请求体。
        if (MediaTypeHeaderValue.TryParse(context.Request.ContentType, out var contentType) &&
            contentType.MediaType.Equals("text/json", StringComparison.OrdinalIgnoreCase))
        {
            contentType.MediaType = "application/json";
            context.Request.ContentType = contentType.ToString();
        }

        try
        {
            if (RequiresAntiforgeryValidation(context))
            {
                await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);
            }

            await next(context);
        }
        catch (AntiforgeryValidationException exception) when (!context.Response.HasStarted)
        {
            logger.LogWarning(exception, "Sirloin API antiforgery validation failed.");
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
        catch (Exception exception) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            await WriteErrorAsync(context, exception);
        }
    }

    private bool RequiresAntiforgeryValidation(HttpContext context)
    {
        var options = antiForgeryOptions.Value;
        var request = context.Request;
        if (!options.AutoValidate || options.AutoValidateIgnoredHttpMethods.Contains(request.Method.ToUpperInvariant()))
        {
            return false;
        }

        // 沿用 ABP MVC 的 Cookie 判断，使浏览器请求和不携带 Cookie 的 API 客户端保持原有行为。
        var cookieNames = context.RequestServices.GetRequiredService<AbpAntiForgeryCookieNameProvider>();
        var authCookie = cookieNames.GetAuthCookieNameOrNull();
        var antiforgeryCookie = cookieNames.GetAntiForgeryCookieNameOrNull();
        return (authCookie is not null && request.Cookies.ContainsKey(authCookie)) ||
            antiforgeryCookie is null || request.Cookies.ContainsKey(antiforgeryCookie);
    }

    private async Task WriteErrorAsync(HttpContext context, Exception exception)
    {
        var services = context.RequestServices;
        context.Response.Clear();

        // Minimal API 在调用处理方法前完成绑定，端点过滤器无法统一转换这些错误。
        if (exception is BadHttpRequestException bindingError)
        {
            if (bindingError.StatusCode != StatusCodes.Status400BadRequest)
            {
                context.Response.StatusCode = bindingError.StatusCode;
                return;
            }

            exception = CreateBindingValidationError(context.Request, bindingError);
        }

        var options = services.GetRequiredService<IOptions<AbpExceptionHandlingOptions>>().Value;
        if (options.ShouldLogException(exception))
        {
            logger.LogException(exception);
        }

        await services.GetRequiredService<IExceptionNotifier>().NotifyAsync(new ExceptionNotificationContext(exception));
        if (exception is AbpAuthorizationException authorizationError)
        {
            await services.GetRequiredService<IAbpAuthorizationExceptionHandler>().HandleAsync(authorizationError, context);
            return;
        }

        context.Response.StatusCode = (int)services.GetRequiredService<IHttpExceptionStatusCodeFinder>()
            .GetStatusCode(context, exception);
        var converter = services.GetRequiredService<IExceptionToErrorInfoConverter>();
        var error = converter.Convert(exception, errorOptions =>
        {
            errorOptions.SendExceptionsDetailsToClients = options.SendExceptionsDetailsToClients;
            errorOptions.SendStackTraceToClients = options.SendStackTraceToClients;
            errorOptions.SendExceptionDataToClientTypes = options.SendExceptionDataToClientTypes;
        });
        context.Response.Headers[AbpHttpConsts.AbpErrorFormat] = "true";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers.Pragma = "no-cache";
        context.Response.Headers.Expires = "-1";
        await context.Response.WriteAsJsonAsync(new RemoteServiceErrorResponse(error), context.RequestAborted);
    }

    private static AbpValidationException CreateBindingValidationError(HttpRequest request, BadHttpRequestException exception)
    {
        if (exception.InnerException is JsonException jsonError)
        {
            return new AbpValidationException([new ValidationResult("请求体的 JSON 格式或字段值无效。", [jsonError.Path ?? "$"])]);
        }

        if (request.RouteValues.TryGetValue("id", out var id) && !Guid.TryParse(id?.ToString(), out _))
        {
            return new AbpValidationException([new ValidationResult("标识格式无效，须为 GUID。", ["id"])]);
        }

        // 分页是当前业务端点唯一接收的查询参数。用字段名定位转换错误，避免依赖框架异常文本。
        foreach (var name in HttpMethods.IsGet(request.Method) ? new[] { "skipCount", "maxResultCount" } : [])
        {
            if (request.Query.TryGetValue(name, out var value) &&
                !int.TryParse(value[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            {
                return new AbpValidationException([new ValidationResult("分页参数须为整数。", [name])]);
            }
        }

        return new AbpValidationException([new ValidationResult("请求体缺失或 JSON 格式无效。", ["request"])]);
    }
}
