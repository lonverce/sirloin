# 管理端用户列表与详情设计

## Context

`UserController` 已使用 Admin 角色和既有的 Bearer、`LocalAdmin` 认证方式。普通用户、登录账户和会话分别存储。用户通过 `SirloinAccountId` 关联账户，启停状态存储在账户上。普通用户验证码验证成功时，会话记录 `VerifyTime`。

## Goals / Non-Goals

前端通过分页列表获取账户状态，用用户 `id` 打开详情查看最近成功登录，用 `sirloinAccountId` 调用现有账户启停接口。本次 API 变更集中在管理端用户列表和详情，沿用现有用户、账户和会话表及登录行为。

## Decisions

| 操作 | 契约 |
| --- | --- |
| `GET /admin-api/users` | 查询参数 `skipCount` 默认 0，`maxResultCount` 默认 20、范围 1–100。响应包含 `items` 和 `totalCount`。每项包含原有用户字段及 `account`（`AccountDto`）。 |
| `GET /admin-api/users/{id}` | 响应在列表项字段外增加可空的 `lastLoginTime`，沿用 API 的日期时间序列化格式。 |

- **列表及详情模型。** 管理端专用响应复用 `UserDto` 的字段和 `AccountDto`。详情在列表项上追加最近登录字段，普通用户资料和开户响应继续使用 `UserDto`。分页响应使用仓库自己的非泛型契约，便于沿用现有的 Swagger Schema ID 生成规则。
- **列表查询。** 在用户仓储中按 `CreationTime DESC, Id DESC` 排序并执行偏移分页。对该页一次取回关联账户，通过左连接保留缺失账户的历史用户。分页总数以普通用户为准，详情才查询会话表，避免列表逐用户查询会话。
- **最近登录。** 在会话仓储先按账户、`Verified` 和非空 `VerifyTime` 筛选，再按 `VerifyTime` 降序读取。角色存在会话的扩展属性中，按现有 `GetRole()` 判断并取首条普通用户会话，避免为此引入数据库专用 JSON 表达式或修改表结构。历史成功会话的过期状态不影响它的登录时间。
- **账户启停。** 移除前一版引入的用户状态路由、请求 DTO 和用户应用服务方法。前端读取 `sirloinAccountId`，作为路径 `{id}` 调用现有 `POST /admin-api/accounts/{id}/disable` 或 `POST /admin-api/accounts/{id}/enable`，再用返回的 `AccountDto.disabled` 更新页面状态。账户路由、HTTP 方法和业务逻辑沿用现有实现。
- **授权与 OpenAPI。** 用户查询继承 `UserController` 的现有管理端授权。为路由、参数、DTO 字段和分页顺序补齐 XML 注释。Swagger 业务流程说明 `id` 用于查询用户详情，`sirloinAccountId` 用于操作账户。同步更新生成文档的覆盖检查。

## Risks / Trade-offs

- **已签发的 JWT。** 禁用即时影响新的验证码申请和登录验证。现有 Bearer 校验按 JWT 自身的有效期执行，前端应把这个动作呈现为禁用后续登录。
- **历史账户缺失。** 列表和详情可返回 `account: null`。前端可以保留这行用户资料，同时将启停按钮设为不可用。
