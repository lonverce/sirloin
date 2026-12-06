# minimal-api-routing Specification

## Purpose

将 Sirloin 自有的管理端、用户端和宿主 HTTP 接口迁移到 Minimal API，保留现有前端接入契约、认证边界、验证规则、错误处理和 Swagger 文档。

## Requirements

### Requirement: Route existing Sirloin operations through Minimal APIs

Sirloin 自有的 20 个业务操作、首页和健康检查 MUST 由 Minimal API 端点提供。管理端 9 个操作和用户端 11 个操作 SHALL 保留原有路径和 HTTP 方法。框架包提供的基础设施接口 SHALL 继续可用。

#### Scenario: Inspect the endpoint inventory after migration

- **WHEN** 检查宿主端点和两个业务 Swagger 文档
- **THEN** 每个既有 Sirloin 业务路径与 HTTP 方法均映射到一个 Minimal API 端点，且两份文档仍分别包含 9 个管理端操作与 11 个用户端操作

#### Scenario: Read the host landing page and health endpoint

- **WHEN** 请求既有首页地址或 `/health`
- **THEN** 首页在开发环境跳转到 Swagger，在其他环境返回 `Sirloin`。健康检查返回 `200` 和 `Sirloin`，沿用现有文本及 JSON 响应格式

### Requirement: Preserve existing authentication and access rules

各业务端点 MUST 保留原有匿名标记、认证方案、角色和资源所有权检查。管理端账户和用户接口 SHALL 保留现有 `LocalAdmin` 及 Bearer 行为。当前会话端点 SHALL 从调用方令牌读取会话 ID。

#### Scenario: Compare access using anonymous, user and administrator credentials

- **WHEN** 客户端访问验证码、管理端账户及用户、排班和当前会话端点
- **THEN** 匿名验证码入口可访问，权限不足和无有效认证分别沿用 `403` 和 `401` 的行为，已认证调用方只能在原有范围内读取或修改资源

### Requirement: Preserve request validation and HTTP responses

业务端点 MUST 保留现有路由及参数约束、JSON 请求媒体类型、DTO 字段、状态码和 ABP 错误结构。验证码响应继续使用字符串判别值 `success`，排班请求继续接受 `$type`。业务写入 SHALL 沿用既有应用服务的事务行为。

#### Scenario: Submit invalid and valid requests after migration

- **WHEN** 客户端提交格式无效的 ID、越界分页、错误 JSON、无效 DTO、原有 JSON 类型的有效请求或现有排班删除请求
- **THEN** 路由匹配、校验与业务错误保持原有状态码及错误结构，字段校验可定位对应输入，有效请求按原契约处理，排班删除成功返回空的 `204`

### Requirement: Preserve generated OpenAPI integration docs

管理端和用户端的 Swagger JSON MUST 保持原有 URL、业务流程、Bearer 安全定义、端点与参数说明、DTO 字段和限制、请求示例及多态映射。

#### Scenario: Integrate against the generated documents

- **WHEN** 前端或 AI Agent 读取两份 Swagger JSON，准备登录、管理用户账号、配置排班或上传月排班
- **THEN** 文档可识别原有调用路径、认证、字段及业务约束，示例按现有 DTO 契约解析，客户端可按原流程对接
