using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Volo.Abp.Http;

namespace Sirloin.Swagger;

internal sealed class BusinessOperationDocumentationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // 空数组显式覆盖文档的全局 Bearer 定义。运行时授权仍由现有端点元数据决定。
        if (context.ApiDescription.ActionDescriptor.EndpointMetadata?.OfType<IAllowAnonymous>().Any() == true)
        {
            operation.Security = [];
        }

        AddErrorResponseSchemas(operation, context);
        DocumentJsonRequest(operation, context);
    }

    private static void AddErrorResponseSchemas(OpenApiOperation operation, OperationFilterContext context)
    {
        var requestType = GetBodyType(context);
        var mayReturnBusinessError = requestType == typeof(CreateSessionByAdminRequest) ||
            requestType == typeof(CreateSessionByUserRequest) || requestType == typeof(SessionVerifyRequest) ||
            requestType == typeof(CreateUserRequest) || requestType == typeof(UpdateArrangementRequest) ||
            requestType == typeof(UploadWorkScheduleRequest);

        foreach (var (statusCode, response) in operation.Responses ?? [])
        {
            if (response is not OpenApiResponse documentedResponse || documentedResponse.Content?.Count > 0 ||
                (statusCode is not ("400" or "404") && !(statusCode == "403" && mayReturnBusinessError)))
            {
                continue;
            }

            documentedResponse.Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new()
                {
                    Schema = context.SchemaGenerator.GenerateSchema(typeof(RemoteServiceErrorResponse), context.SchemaRepository)
                }
            };
            if (statusCode == "403")
            {
                documentedResponse.Description += " 业务拒绝可能携带错误对象，授权拒绝可能没有响应体。";
            }
        }
    }

    private static void DocumentJsonRequest(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.RequestBody?.Content is not { } mediaTypes || GetBodyType(context) is not { } type)
        {
            return;
        }

        // 端点在授权后才校验媒体类型。API Explorer 只提供请求体类型，由此恢复原有 JSON 媒体类型的文档。
        if (!mediaTypes.TryGetValue("application/json", out var content))
        {
            content = new OpenApiMediaType { Schema = context.SchemaGenerator.GenerateSchema(type, context.SchemaRepository) };
            mediaTypes["application/json"] = content;
        }

        mediaTypes.TryAdd("text/json", new OpenApiMediaType { Schema = content.Schema });
        mediaTypes.TryAdd("application/*+json", new OpenApiMediaType { Schema = content.Schema });

        if (type == typeof(SessionVerifyRequest))
        {
            content!.Example = new JsonObject { ["verifyCode"] = "123456" };
        }
        else if (type == typeof(UpdateArrangementRequest))
        {
            content!.Example = JsonNode.Parse("""
                {
                  "mapItems": [
                    { "$type": "create", "name": "早", "baseItemId": "11111111-1111-1111-1111-111111111111", "preOt": 1 },
                    { "$type": "update", "id": "22222222-2222-2222-2222-222222222222", "baseItemId": "11111111-1111-1111-1111-111111111111", "supportAutoAdd": true, "isAutoAddByPost": true },
                    { "$type": "delete", "id": "33333333-3333-3333-3333-333333333333" }
                  ],
                  "offItems": [{ "$type": "create", "name": "休" }]
                }
                """);
        }
        else if (type == typeof(UploadWorkScheduleRequest))
        {
            content!.Example = CreateScheduleExample();
        }
    }

    private static Type? GetBodyType(OperationFilterContext context) =>
        context.ApiDescription.ParameterDescriptions.FirstOrDefault(parameter => parameter.Source == BindingSource.Body)?.Type;

    private static JsonObject CreateScheduleExample()
    {
        const int year = 2028;
        const int month = 2;
        var days = new JsonArray();
        for (var day = 1; day <= DateTime.DaysInMonth(year, month); day++)
        {
            days.Add(day % 7 == 0 ? null : new JsonObject { ["baseItemId"] = "SHIFT-001" });
        }

        return new JsonObject
        {
            ["year"] = year,
            ["month"] = month,
            ["storeId"] = "STORE-001",
            ["brand"] = "BRAND-001",
            ["personalSchedules"] = new JsonArray(new JsonObject
            {
                ["staffId"] = "ABC123456",
                ["staffName"] = "示例员工",
                ["items"] = days
            })
        };
    }
}
