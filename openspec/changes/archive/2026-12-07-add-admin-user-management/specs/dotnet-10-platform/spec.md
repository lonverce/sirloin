# .NET 10 平台兼容性规格增量

## MODIFIED Requirements

### Requirement: Preserve API authentication and data contracts

升级后的宿主 SHALL 保持现有 HTTP 路由、请求与响应 DTO、JWT 认证规则、JSON 多态判别字段和对象映射结果。管理员会话申请请求按 `admin-authentication` 规格执行。管理员用户详情响应按 `admin-user-management` 规格扩展，保留原有字段名称、类型和业务含义。Swagger SHALL 继续提供 `user-api` 与 `admin-api` 文档及 Bearer 安全定义。

#### Scenario: Existing valid JWT authenticates

- **WHEN** 使用升级前相同的有效测试密钥和配置签发的 JWT 请求现有受保护端点
- **THEN** 请求按原认证方案完成认证，所需身份声明保持一致

#### Scenario: Invalid credentials remain rejected

- **WHEN** 未携带 JWT、携带过期 JWT 或签名无效 JWT 的请求访问现有受保护端点
- **THEN** 宿主按原契约拒绝请求，不能因框架升级绕过认证

#### Scenario: Mapping and polymorphic JSON remain compatible

- **WHEN** 映射账户、用户、会话和排班实体，并序列化及反序列化包含 MapItem 与 OffItem 的排班 DTO
- **THEN** 既有字段值、条目类型及多态判别字段保持兼容，嵌套集合能够正确往返

#### Scenario: Swagger documents are generated

- **WHEN** 在启用 Swagger 的开发环境请求 `/swagger/user-api/swagger.json` 和 `/swagger/admin-api/swagger.json`
- **THEN** 两份文档均成功生成，保留原有 API 分组、多态模型及 Bearer 安全定义
