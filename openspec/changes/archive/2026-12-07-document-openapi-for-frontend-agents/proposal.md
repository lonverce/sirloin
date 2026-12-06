# 完善前端 Agent 使用的 OpenAPI 文档

## Why

现有 Swagger JSON 给出了路由和类型，但前端 Agent 无法据此判断调用顺序、字段来源和业务限制。源码中的部分 DTO 注释也尚未进入生成结果。

## What Changes

- 让现有 `user-api` 和 `admin-api` 的 19 个业务操作输出接口摘要、调用条件、输入输出、副作用和关键错误说明。
- 补齐所有业务请求和响应 DTO 的注释，包括嵌套类型、多态分支和可见字段。说明字段语义、取值来源、已有约束和空值行为，并为容易误用的请求提供示例。
- 在 OpenAPI JSON 内说明邮箱验证码登录、管理员开户及账号启停、排班同步与上传的调用流程。认证信息按端点实际行为呈现，前端 Agent 可以区分匿名操作和受保护操作。
- 以生成后的两份 JSON 做覆盖和兼容性检查，沿用现有业务接口、Swagger 分组、认证行为和 JSON 结构。

## Capabilities

### New Capabilities

- `openapi-integration-docs` — 规定业务操作、契约字段、业务流程和认证要求在 OpenAPI 文档中的说明及验收。

### Modified Capabilities

## Impact

- 影响 HTTP 控制器和契约注释、XML 文档生成、Swagger 配置及测试宿主。前端 Agent 继续从既有地址获取 JSON。
- 两份业务文档沿用当前收录边界。`/health` 继续作为独立运维端点。
