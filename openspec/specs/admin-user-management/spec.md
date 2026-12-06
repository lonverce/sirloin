# admin-user-management Specification

## Purpose

让管理员在现有授权范围内分页查阅普通用户和关联登录账户，了解最近成功登录时间，并从用户资料取得调用现有账户接口所需的账户 ID。

## Requirements

### Requirement: List managed users with pagination

`GET /admin-api/users` MUST 在现有管理端授权下返回 `items` 和 `totalCount`。列表项 SHALL 包含现有用户资料及关联账户 `account`，账户信息包含 `disabled`。排序 SHALL 按用户创建时间降序，同一时间以用户 ID 降序作为稳定次序。接口 MUST 校验 `skipCount` 非负，`maxResultCount` 在 1 至 100 之间，缺省值分别为 0 和 20。

#### Scenario: List enabled and disabled users

- **WHEN** 管理员请求某一页用户
- **THEN** 系统返回该页普通用户和分页前的总数，包含启用和禁用账户。旧用户若缺少关联账户，仍可在列表中看到，`account` 返回 `null`

#### Scenario: Request an empty or invalid page

- **WHEN** 偏移超出范围，或请求传入非法的偏移或页大小
- **THEN** 偏移合法但无数据时返回空 `items` 和正确总数，非法参数返回 HTTP 400

### Requirement: Show last successful login in user details

`GET /admin-api/users/{id}` MUST 保留原有用户字段，并增加关联账户 `account` 和最近成功登录时间 `lastLoginTime`。最近登录 SHALL 取该用户关联账户已验证成功的普通用户会话中最新的验证码验证时间。没有符合条件的记录时 MUST 返回 `null`。

#### Scenario: Read login history for a known user

- **WHEN** 管理员查询有成功会话、新近失败或待验证会话的用户
- **THEN** 返回用户与其账户信息（缺失时为 `null`），最近登录采用最新成功验证时间，已过期的成功会话仍可以作为历史记录，管理员会话不参与计算

#### Scenario: Read a user without a successful login

- **WHEN** 管理员查询一个从未成功登录的用户，或查询不存在的用户 ID
- **THEN** 已知用户的 `lastLoginTime` 为 `null`，不存在的用户返回 HTTP 404

### Requirement: Identify the linked account for account management

用户列表项和详情 MUST 返回 `sirloinAccountId`。管理端 Swagger JSON SHALL 说明该字段是现有 `POST /admin-api/accounts/{id}/disable` 和 `POST /admin-api/accounts/{id}/enable` 的路径参数，并以用户 `id` 查询用户详情。账户启停 SHALL 沿用现有账户端点和鉴权规则。

#### Scenario: Manage a linked account from user details

- **WHEN** 管理员使用用户详情返回的 `sirloinAccountId` 调用现有账户停用接口，再调用现有账户启用接口
- **THEN** 停用返回 `disabled: true` 并阻止该账户申请验证码和通过验证码取得新令牌，启用返回 `disabled: false` 并恢复原登录流程。在账户停用前签发的 JWT 继续按原规则验证

#### Scenario: Read a user with a missing linked account

- **WHEN** 管理员读取缺少关联账户记录的用户
- **THEN** 响应保留该用户的资料，`account` 为 `null`，Swagger 说明此时前端应将账户启停操作设为不可用
