# openapi-integration-docs Specification

## Purpose

规定前端开发者和 AI Agent 如何仅凭 Sirloin 生成的 OpenAPI JSON 识别业务操作、字段来源、调用顺序、约束和失败处理，从而可靠接入管理端和用户端。

## Requirements

### Requirement: Describe every business operation in the generated documents

`admin-api` 与 `user-api` 的每个业务操作 MUST 在生成的 OpenAPI JSON 中提供非空摘要和业务说明。说明 SHALL 包含用途、适用角色、输入来源、成功结果、关键业务失败和适用的副作用。客户端可传入的路径和查询参数 MUST 有含义说明。

#### Scenario: Inspect the generated operation inventory

- **WHEN** 客户端取得管理端和用户端的两份 OpenAPI JSON
- **THEN** 两份文档中的所有业务操作及其客户端参数均有业务说明，原有路由和 HTTP 方法继续可识别

#### Scenario: Distinguish anonymous and authenticated operations

- **WHEN** 客户端检查验证码申请、验证码校验及受保护业务操作
- **THEN** 匿名操作的认证元数据允许在取得令牌前调用，受保护操作说明 Bearer 认证和适用角色

### Requirement: Describe request response and polymorphic model fields

每个公开请求或响应 DTO 及其嵌套和多态类型 MUST 在 OpenAPI JSON 中说明模型和字段的业务含义。字段说明 SHALL 记录实际适用的标识来源、单位、允许值、范围、空值、缺省值及字段间约束。继承字段的定义 SHALL 可从当前模型或其引用读取。

#### Scenario: Interpret an arrangement mapping update

- **WHEN** 客户端从 JSON 读取排班配置更新请求
- **THEN** 客户端可以区分班次映射和休假映射的操作类型、各分支的 `$type` 字符串值、所需字段、标识来源及对应分支中实际使用的字段

#### Scenario: Interpret email verification results

- **WHEN** 客户端从 JSON 解析验证码验证的成功和失败结果
- **THEN** 客户端可区分字符串判别值 `"true"` 和 `"false"`，取得各分支的字段说明以及令牌、会话期限和剩余验证次数的用途

### Requirement: Document workflows usable without separate source access

OpenAPI JSON MUST 描述客户端完成邮箱验证码登录、管理员开户和账号启停、排班配置与上传所需的业务顺序。文档 SHALL 提供关键请求示例和常见错误的处理提示，示例中的字段及取值形式与运行时契约一致。

#### Scenario: Complete email verification and use the issued token

- **WHEN** 客户端仅根据相应文档接入管理员或普通用户登录流程
- **THEN** 客户端能找到申请和验证路径，知道如何传递会话 ID、识别验证码验证结果，以及如何使用签发的令牌访问角色匹配的接口

#### Scenario: Prepare a valid monthly schedule upload

- **WHEN** 客户端仅根据用户端文档准备门店排班上传
- **THEN** 客户端能找到同步门店配置和查询详情的路径，区分中智班次 ID 与站内 ID，理解可上传月份以及日数组长度、日期索引和 `null` 的含义
