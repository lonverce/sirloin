# 管理员邮箱验证码登录设计

## Context

`SessionAppService.CreateByAdminAsync` 在发送验证码前校验 `Admin:EmailAddress` 和 `Admin:PasswordStringFormat`。管理员接下来通过现有验证码验证接口获取 Admin JWT。

## Goals / Non-Goals

改动限定在管理员申请会话时的动态口令及其请求字段、配置和文档。`LocalAdmin`、管理接口授权及普通用户登录均沿用现有实现。

## Decisions

- **申请会话。** `CreateSessionByAdminRequest` 只声明 `emailAddress`，继续使用现有格式验证和不区分大小写的邮箱匹配。通过邮箱校验后沿用原有的验证码生成、会话保存和邮件发送逻辑。收件人仍取服务器配置中的管理员邮箱，邮箱不匹配时继续返回原错误码，更新中文提示以反映当前校验条件。
- **配置与文档。** 删除 `AdminSessionOptions.PasswordStringFormat` 及仓库的配置示例，从开发文档中去掉口令步骤。现有部署配置中遗留的键由绑定器忽略。

## Risks / Trade-offs

- 配置邮箱匹配后即可申请邮件，现有发码逻辑及验证码验证约束保持原样。该流程移除了动态口令这一前置校验。

## Migration Plan

管理员调用方继续使用两条现有路由。Swagger 的会话申请请求只展示邮箱字段。开发环境按现有日志机制获取验证码，既有有效 JWT 按原有有效期使用。
