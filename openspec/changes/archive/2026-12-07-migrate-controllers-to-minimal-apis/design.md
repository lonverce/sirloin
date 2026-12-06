# Sirloin Minimal API 迁移设计

## Context

当前宿主使用 .NET 10、ABP 10.7.1 和 Swashbuckle 10.2.3。六个业务 Controller 提供 20 个操作，宿主的 HomeController 提供首页和健康检查。现有 Swagger 从 Controller XML 注释和 DTO 生成两份文档。业务异常、参数绑定和响应格式的一部分由 ABP 的 MVC 集成处理。

## Goals / Non-Goals

迁移 Sirloin 自有 HTTP 端点，保留前端已接入的业务契约。继续使用现有应用服务、ABP 集成与 Swagger 生成器，将兼容代码集中在 HTTP 边界。ABP 和 Swashbuckle 包自带的框架端点继续由原模块注册。

## Decisions

### 路由和授权

业务端点放在 `Sirloin.HttpApi`，按现有资源组织命名处理方法，通过 `MapGroup` 和 `MapGet`、`MapPost`、`MapPut`、`MapDelete` 显式注册。宿主在现有端点配置中挂载业务组和首页、健康检查。处理方法通过 DI 获取应用服务、当前用户及请求取消令牌。迁移完成后移除 Sirloin 自有 Controller、其基类及专用 MVC Application Part 注册。保留 ABP/Swashbuckle 的框架集成。

| 现有路由 | 操作数 | 授权 |
| --- | --- | --- |
| `/admin-api/sessions`、`/admin-api/sessions/{id}/verification` | 2 | 匿名 |
| `/admin-api/users`、`/admin-api/users/{id}` | 3 | Admin，沿用 `LocalAdmin,Bearer` |
| `/admin-api/accounts/{id}` 及启停路径 | 3 | Admin，沿用 `LocalAdmin,Bearer` |
| `/admin-api/my/session` | 1 | 现有 Bearer 认证，返回令牌本身的会话 |
| `/user-api/sessions`、`/user-api/sessions/{id}/verification` | 2 | 匿名 |
| `/user-api/my/session` | 1 | 现有 Bearer 认证，返回令牌本身的会话 |
| `/user-api/my/user`、`/user-api/my/account` | 2 | User，沿用 Bearer |
| `/user-api/arrangements`、详情及同步路径 | 5 | User，沿用 Bearer 和配置归属校验 |
| `/user-api/schedules` | 1 | User，沿用 Bearer |

两条 `/my/session` 保留当前仅要求有效 Bearer 的规则，其他端点逐项迁移现有授权元数据。匿名验证端点继续由应用服务根据会话决定令牌角色。保留 `LocalAdmin` 处理器和启用范围。

### 绑定、错误和响应

- 按原路由模板保留约束。账户、用户和验证码会话的 `id` 转换失败保持 `400`，排班的 `{id:guid}` 匹配失败保持 `404`。分页保留 `skipCount=0` 和 `maxResultCount=20`、范围 `1–100`。DTO 校验及业务规则继续使用 ABP 应用服务，补齐迁移前由 MVC 提供的分页和绑定校验。
- 在业务端点的 HTTP 边界使用统一的异常处理，复用 ABP 的 `IExceptionToErrorInfoConverter`、`IHttpExceptionStatusCodeFinder` 和异常输出配置。用现有 `RemoteServiceErrorResponse` 表达业务、未找到和参数校验错误。Minimal API 的绑定失败发生在端点过滤器之前，通过 HTTP 异常处理统一转换绑定 `400`。保留不支持的请求媒体类型 `415` 以及由认证授权中间件直接返回的 `401` 和 `403`。参数错误保留字段定位和 ABP 错误结构，框架诊断文案可随绑定器变化。 [ASP.NET Core 绑定和过滤器](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/min-api-filters?view=aspnetcore-10.0) · [ABP 异常处理源码](https://raw.githubusercontent.com/abpframework/abp/10.7.1/framework/src/Volo.Abp.AspNetCore/Volo/Abp/AspNetCore/ExceptionHandling/AbpExceptionHandlingMiddleware.cs)
- 沿用现有 JSON 命名、日期时间和多态规则。使用保留声明类型的响应，让会话验证的字符串 `success` 与排班请求的 `$type` 正常序列化和反序列化。保留 Swagger 已公布的 `application/json`、`application/*+json` 与 `text/json` 请求格式，其中 `text/json` 在 JSON 绑定前按兼容别名处理。排班删除和同步成功明确返回无响应体的 `204`。
- 继续通过 DI 解析 ABP 应用服务，复用验证和工作单元拦截。验证写入事务及回滚，并确认读取端点仍走原有只读缓存路径。 [ABP 工作单元文档](https://abp.io/docs/10.7/framework/architecture/domain-driven-design/unit-of-work)

### 首页、健康检查和 Swagger

- 显式映射 `/`、`/Home`、`/Home/Index/{id?}` 的首页读取。直接从 DI 获取宿主环境，开发环境跳转到 `/swagger`，其他环境返回 `Sirloin`。`/health` 保持匿名 `GET`、`200` 与 `Sirloin`，保留默认纯文本及请求 JSON 时的响应形式。
- 启用端点 API Explorer，复用现有 `AddAbpSwaggerGen`、业务描述过滤器、Swagger JSON 和 UI 路径。将 Controller 的 XML 业务说明迁移到命名处理方法，沿用既有 DTO 注释、请求示例、多态映射、操作分组和安全元数据。对 ApiExplorer 中缺失的路径、查询参数说明以端点元数据补齐。首页、健康检查及框架端点继续按现有业务路径过滤规则排除在两份业务文档之外。 [ASP.NET Core OpenAPI 端点元数据](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/include-metadata?view=aspnetcore-10.0) · [Swashbuckle 操作 XML 注释](https://raw.githubusercontent.com/domaindrivendev/Swashbuckle.AspNetCore/v10.2.3/src/Swashbuckle.AspNetCore.SwaggerGen/XmlComments/XmlCommentsOperationFilter.cs)

## Risks / Trade-offs

- ABP 的现有异常处理中间件依赖 MVC 动作信息。迁移时使用面向 Minimal API 的 HTTP 异常边界复用 ABP 转换器，并以当前离线宿主的状态码、错误结构和字段定位为基线。
- ABP Swashbuckle 模块依赖 MVC，并提供 Swagger UI 使用的 CSRF Cookie 端点。保留框架依赖和注册，同时验证 Sirloin 自有路由均由 Minimal API 提供。 [ABP Swashbuckle 模块依赖](https://raw.githubusercontent.com/abpframework/abp/10.7.1/framework/src/Volo.Abp.Swashbuckle/Volo/Abp/Swashbuckle/AbpSwashbuckleModule.cs)
