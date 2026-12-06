using System;
using Microsoft.OpenApi;
using Sirloin.Sessions;
using Swashbuckle.AspNetCore.SwaggerGen;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Http;

namespace Sirloin.Swagger;

internal sealed class BusinessSchemaDocumentationFilter : ISchemaFilter
{
    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is not OpenApiSchema model)
        {
            return;
        }

        // 为引用字段添加说明时，Swashbuckle 会生成 allOf 包装，并把引用记录标为可空。
        // 会话验证成功时始终返回这三项信息，保留原有引用的非空约定。
        if (context.MemberInfo?.DeclaringType == typeof(SessionVerifySuccessResult) && model.AllOf?.Count == 1)
        {
            model.Type = model.Type == JsonSchemaType.Null ? null : model.Type & ~JsonSchemaType.Null;
        }

        // 继承自框架的 ID 以及 JSON 判别字段没有本地 CLR 属性注释。
        if (typeof(EntityDto<Guid>).IsAssignableFrom(context.Type))
        {
            Describe(model, "id", GetEntityIdDescription(context.Type));
        }

        if (context.Type == typeof(SessionVerifyResult))
        {
            Describe(model, "success", "字符串判别值。\"true\" 表示验证成功并签发令牌，\"false\" 表示验证码不匹配。");
        }
        else if (context.Type == typeof(UpsertMapItemDto))
        {
            Describe(model, "$type", "字符串操作类型：create 创建映射，update 更新映射，delete 删除映射。");
        }
        else if (context.Type == typeof(UpsertOffItemDto))
        {
            Describe(model, "$type", "字符串操作类型：create 创建休假映射，delete 删除休假映射。");
        }
        else if (context.Type == typeof(SirloinSessionStatus))
        {
            model.Description = "会话状态：0 无效，1 待验证，2 已拒绝，3 已验证。";
        }
        else if (context.Type == typeof(SirloinSessionCreateType))
        {
            model.Description = "会话创建方式：0 未知，1 邮箱验证码，2 密码方式枚举值。当前邮箱入口创建值为 1 的会话。";
        }
        else if (context.Type == typeof(StaffWorkScheduleDto))
        {
            DocumentRestDays(model);
        }
        else if (context.Type == typeof(RemoteServiceErrorResponse))
        {
            model.Description = "业务异常或字段验证失败时可能返回的公共错误响应。";
            Describe(model, "error", "本次异常的错误信息。鉴权中间件拒绝请求时可能没有此响应体。");
        }
        else if (context.Type == typeof(RemoteServiceErrorInfo))
        {
            model.Description = "公共错误信息。前端可按稳定的业务错误码区分处理分支。";
            Describe(model, "code", "业务错误码，例如 SE:VerifyExpired。无对应错误码时可能为 null。");
            Describe(model, "message", "用于向调用者说明失败原因的消息。消息可能是本地化文本。");
            Describe(model, "details", "服务端允许公开的补充说明，缺省时可能为 null。");
            Describe(model, "data", "随业务错误码附带的键值数据，字段取决于具体错误，可能为 null。");
            Describe(model, "validationErrors", "字段校验失败时的错误列表，其他错误可能没有此数据。");
        }
        else if (context.Type == typeof(RemoteServiceValidationErrorInfo))
        {
            model.Description = "一条字段或跨字段校验错误。";
            Describe(model, "message", "本条校验错误的说明。");
            Describe(model, "members", "涉及的请求字段名。跨字段或对象级校验可能没有对应字段名。");
        }
    }

    private static void Describe(OpenApiSchema model, string name, string description)
    {
        if (model.Properties?.TryGetValue(name, out var property) == true && property is OpenApiSchema field)
        {
            field.Description ??= description;
        }
    }

    private static void DocumentRestDays(OpenApiSchema model)
    {
        if (model.Properties?.TryGetValue("items", out var property) != true ||
            property is not OpenApiSchema { Items: { } shift } days)
        {
            return;
        }

        // OpenAPI 3.0 的引用不能直接表达可空。第二个联合分支仅接受 null，表示休假。
        days.Items = new OpenApiSchema
        {
            AnyOf = [shift, new OpenApiSchema { Type = JsonSchemaType.Object | JsonSchemaType.Null, Enum = [null!] }]
        };
    }

    private static string GetEntityIdDescription(Type type) => type.Name switch
    {
        nameof(AccountDto) => "站内登录账户 GUID，用于管理端查询、启用或禁用账户。",
        nameof(UserDto) => "站内用户 GUID，用于查询用户资料。管理员登录结果中的用户信息用于展示。",
        nameof(AdminUserSummaryDto) or nameof(AdminUserListItemDto) or nameof(AdminUserDetailDto) =>
            "站内用户 GUID，用于查询管理端用户详情。账户操作使用 sirloinAccountId。",
        nameof(ArrangementDto) or nameof(ArrangementListDto) => "站内门店排班配置 GUID，用于查询、修改或删除配置。",
        nameof(BaseItemDto) => "站内基本班次 GUID，供配置班次映射使用。排班上传的班次 ID 使用 externalId。",
        nameof(MapItemDto) => "站内班次映射 GUID，用于更新或删除此映射。",
        nameof(OffItemDto) => "站内休假映射 GUID，用于删除此映射。",
        nameof(SessionDto) or nameof(VerifyingSessionDto) => "站内会话 GUID。待验证时用于验证码验证路由。",
        _ => "Sirloin 内部实体的 GUID。"
    };
}
