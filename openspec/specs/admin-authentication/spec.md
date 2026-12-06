# admin-authentication Specification

## Purpose

规定 Sirloin 管理员通过预先配置的邮箱申请登录验证码，以及如何使用现有的会话验证流程取得管理员令牌。

## Requirements

### Requirement: Request an administrator email code

管理员登录申请 MUST 仅要求邮箱。应用 MUST 只为配置的管理员邮箱创建登录会话，并将验证码仅投递至该邮箱。申请接口只返回待验证会话信息。

#### Scenario: Request a code for the configured mailbox

- **WHEN** 调用方在 `POST /admin-api/sessions` 提交与配置匹配的邮箱地址
- **THEN** 应用发送验证码并返回现有格式的待验证会话，令牌在验证码验证成功后才签发

#### Scenario: Request a code for a different mailbox

- **WHEN** 调用方提交与配置不匹配的邮箱
- **THEN** 应用拒绝申请，且不会创建会话或发送验证码

### Requirement: Preserve administrator email verification

管理端 MUST 继续使用现有邮箱会话验证接口及验证结果契约。管理员验证码的有效期、重试和令牌签发保持现有行为。

#### Scenario: Verify a valid administrator code

- **WHEN** 调用方在 `POST /admin-api/sessions/{id}/verification` 提交该管理员会话的有效验证码
- **THEN** 应用按现有流程返回验证成功结果和 Admin JWT

#### Scenario: Verify a wrong or expired code

- **WHEN** 验证码不匹配、已过期或已达到失败次数上限
- **THEN** 应用按现有流程处理失败并拒绝签发令牌
