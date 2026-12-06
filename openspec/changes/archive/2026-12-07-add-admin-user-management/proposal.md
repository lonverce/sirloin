# 增加管理端用户列表与详情

## Why

管理端可以创建用户、按 ID 查询基础资料，并通过账户接口启停登录账户。管理页面还需要分页查找用户，查看关联账户状态和最近一次成功登录时间，并从用户资料取得账户 ID 以调用现有账户接口。

## What Changes

- 新增 `GET /admin-api/users`，分页返回普通用户、关联账户及账户状态。
- 扩展 `GET /admin-api/users/{id}`，保留原有用户字段，追加关联账户和最近一次成功登录时间。没有历史成功登录时返回 `null`。
- 撤回原提案中的用户状态接口。前端用列表或详情返回的 `sirloinAccountId` 调用现有 `POST /admin-api/accounts/{id}/disable` 或 `POST /admin-api/accounts/{id}/enable`。
- 更新管理端 Swagger JSON，说明分页规则、最近登录时间的取值，以及从用户查询到调用账户接口的流程。

## Capabilities

### New Capabilities

- `admin-user-management` — 定义管理端用户列表、详情及关联账户标识的使用方式。

### Modified Capabilities

- `dotnet-10-platform` — 记录管理员用户详情响应的兼容扩展。

## Impact

- 复用现有用户、账户和会话数据以及管理端授权，现有创建用户、账户管理及普通用户资料接口保持原样。
- 账户停用按既有规则阻止申请验证码和验证后获取新令牌。已经签发的 JWT 继续按原有效期验证。
