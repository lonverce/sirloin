# 管理员使用邮箱验证码登录

## Why

管理员目前需要先通过配置生成的动态口令校验，才能申请邮箱验证码。本次移除这一前置校验，使管理员可以直接申请邮箱验证码。

## What Changes

- **BREAKING**　管理员登录申请移除 `password` 字段，项目配置移除 `Admin:PasswordStringFormat`。
- 使用原有路由申请验证码，仅向服务器配置的管理员邮箱发送。仍通过原有验证码验证接口获取 Admin JWT。
- `LocalAdmin`、管理接口授权、普通用户登录和现有验证码行为均沿用当前实现。

## Capabilities

### New Capabilities

- `admin-authentication` — 定义管理员邮箱验证码申请及现有验证接口的行为。

### Modified Capabilities

- `dotnet-10-platform` — 记录管理员登录申请请求的兼容性例外。

## Impact

- 涉及管理员会话申请 DTO、应用服务、管理员配置及开发文档。
- 管理端调用方可以在原有申请接口只提交邮箱。当前仓库中可用 Swagger 走完整管理端登录流程。
