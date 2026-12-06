# 将 Sirloin Controller 迁移到 Minimal API

## Why

Sirloin 既有 Controller 主要负责路由、授权和调用应用服务。迁移到 ASP.NET Core Minimal API 后，可以在端点注册处查看路由及其授权，并继续使用现有业务实现和前端接入契约。

## What Changes

- 将 Sirloin 自有的 20 个管理端和用户端操作，以及宿主首页和健康检查，从 Controller 迁移到 Minimal API。移除被替换的 Sirloin Controller 及其注册。
- 保留业务路由、HTTP 方法、请求和响应 DTO、认证方案、访问范围、参数约束、状态码及 ABP 错误响应结构。继续通过依赖注入调用现有应用服务。
- 沿用 `admin-api` 与 `user-api` 的 Swagger JSON、业务流程说明、字段注释和示例，保证前端可继续按现有文档对接。
- 修复首页现有的环境参数绑定错误，按原处理意图在开发环境跳转至 Swagger，在其他环境返回 `Sirloin`。保留现有首页访问路径和 `/health` 契约。

## Capabilities

### New Capabilities

- `minimal-api-routing` — 定义 Sirloin 自有 HTTP 端点的 Minimal API 路由和迁移兼容要求。

### Modified Capabilities

无。现有管理端登录、用户管理、聚合缓存和 OpenAPI 对接规范继续适用。

## Impact

- 涉及 `Sirloin.HttpApi`、HTTP 宿主、Swagger 配置及契约回归测试。应用层、领域层和数据库沿用现有实现。
- 迁移范围为 Sirloin 自有端点。现有 ABP 与 Swashbuckle 包提供的框架端点继续由原模块提供，包括 Swagger 使用的 CSRF Cookie 端点。
