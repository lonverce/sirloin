# dotnet-10-platform Specification

## Purpose

规定 Sirloin 的 .NET 10 项目与稳定依赖基线、HTTP 与持久化兼容性、面向现有 ECS / RDS MySQL 8.0 / Tair 环境的本地发布产物及验收边界。本地验证不依赖 Docker、MySQL 或 Redis，不包含云端部署及生产服务操作。

## Requirements

### Requirement: Consistent .NET 10 project and SDK baseline

仓库全部生产、宿主和测试项目 MUST 以 `net10.0` 为唯一目标框架。仓库 SHALL 声明稳定 .NET 10 SDK 选择规则，允许同一主次版本的兼容稳定 SDK，不接受预览 SDK 或隐式回退至 .NET 9。

#### Scenario: Build every repository project

- **WHEN** 开发者使用满足 SDK 规则的 .NET 10 SDK 还原并以 Release 配置构建解决方案及未包含在解决方案中的项目
- **THEN** 全部 12 个项目成功构建，且不存在目标为 `net9.0` 的项目

#### Scenario: SDK prerequisite is not satisfied

- **WHEN** 构建环境仅安装 .NET 9 SDK
- **THEN** SDK 选择失败并提示安装所需 SDK，不使用 .NET 9 完成构建

### Requirement: Compatible stable dependency graph

项目 MUST 使用同一稳定 10.x 版本的全部 `Volo.Abp.*` 依赖，以及兼容的 ASP.NET Core 10、EF Core 10、数据库 Provider 和设计时工具。依赖还原 MUST 不依赖预览包或忽略包降级、版本冲突和目标框架不兼容诊断。

#### Scenario: Restore the selected dependency set

- **WHEN** 在 .NET 10 SDK 下还原全部项目并检查直接及传递依赖
- **THEN** 还原成功，ABP 版本一致，EF Core 运行时、MySQL / SQLite Provider 和设计时工具的版本范围兼容，确切版本与验证结果被记录

#### Scenario: Stable MySQL dependency requirements cannot be met

- **WHEN** 找不到兼容目标 ABP 与 EF Core 10 的稳定 MySQL Provider 组合
- **THEN** 实施记录明确阻塞原因及候选组合，不以预览包、切换数据库或混用 EF Core 9 宣称升级完成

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

### Requirement: Preserve MySQL schema history and persisted data

升级 MUST 保留面向 Aliyun RDS MySQL 8.0 的配置及现有迁移历史，并提供能够在目标依赖下工作的运行时与设计时 DbContext 配置。实施 SHALL 离线检查模型差异和迁移 SQL，仅在差异必要且已审查时生成新迁移；不得为通过构建重建历史迁移，不得连接生产库或执行迁移。

#### Scenario: Existing RDS configuration remains compatible

- **WHEN** 检查升级后的运行时配置、模型和既有迁移代码
- **THEN** 目标数据库仍为 MySQL 8.0，既有 RDS 连接配置约定及迁移历史得到保留，不引入未审查的表重建或数据清理操作，并明确真实 RDS 执行和旧数据读写未经本地验证

#### Scenario: Design-time checks run without a database connection

- **WHEN** 使用仓库约束的 EF 工具和占位连接配置离线创建 DbContext、检查模型并生成完整迁移链的 MySQL 8.0 SQL
- **THEN** 检查及 SQL 生成成功，不通过自动探测连接本地 MySQL 或生产 RDS，生成的脚本仅用于审查而不执行到数据库

#### Scenario: Provider change produces schema differences

- **WHEN** 目标 Provider 与现有模型快照比较产生差异
- **THEN** 验证记录区分 Provider 注解变化和必要结构变化，非空迁移及 SQL 经审查后方可纳入升级

### Requirement: Preserve Tair integration without local external services

升级 SHALL 保留既有 Aliyun Tair 连接配置、缓存、Data Protection 密钥持久化和分布式锁集成路径。本地验证 MUST 不依赖 Docker、MySQL、Redis 或真实 Tair 连接；测试替身 MUST 限定在测试环境，不改变生产服务的实现。

#### Scenario: Tair integration configuration is preserved

- **WHEN** 检查升级后的客户端依赖、`Redis:Configuration` 读取路径及相关服务注册
- **THEN** Tair 配置约定和缓存、密钥持久化、分布式锁集成路径保持兼容，不硬编码实例地址、凭据或未知的 Tair 版本与连接模式

#### Scenario: Run regression tests without cloud connections

- **WHEN** 在没有 Docker、MySQL 和 Redis 的本机执行回归测试
- **THEN** 测试使用 SQLite、临时测试密钥和必要的测试替身完成，不连接真实 RDS / Tair，也不将生产实现改为测试实现

### Requirement: Locally verified publish output without deployment

当前 HTTP API 宿主 SHALL 能以 Release 配置生成 .NET 10 发布产物。交付 MUST 保持现有 ECS 部署方式作为环境约束，不执行发布上传、远程运行时安装、服务重启或数据库迁移。Dockerfile、Compose 与旧数据库部署模板不在本次修改或验收范围。

#### Scenario: Publish the host locally

- **WHEN** 在本机对 `host/Sirloin.HttpApi.Host/Sirloin.HttpApi.Host.csproj` 执行 Release 发布
- **THEN** 成功生成包含实际入口 `sirloin.dll`、运行时配置及依赖清单的发布输出，无需连接 RDS / Tair 或启动生产宿主

#### Scenario: Health endpoint is checked in a test host

- **WHEN** 使用隔离外部连接的测试宿主访问 `/health`
- **THEN** 返回 HTTP 200 和 `Sirloin`，结果标为测试宿主验证，不作为真实发布宿主或 ECS 已启动的证据

#### Scenario: Developer follows deployment documentation

- **WHEN** 开发者查看升级后的构建及运行说明
- **THEN** 能找到准确的本地构建、测试与发布命令，识别 ECS / RDS MySQL 8.0 / Tair 环境约束、配置约定及 .NET 10 运行时要求，并识别遗留 Docker / Compose 模板不属于本次有效交付入口

### Requirement: Evidence-based upgrade acceptance

本次实现验收 MUST 包括 Release 还原与构建、全部项目覆盖、无需外部服务的实际测试、宿主本地发布和 MySQL 8.0 离线设计时 / SQL 检查。验证记录 SHALL 包含命令、结果、实际测试数量和边界说明。真实 ECS 启动、RDS 迁移 / 数据回归和 Tair 集成检查 SHALL 明确列为本次未执行的后续验证事项，不作为本次本地实现完成的前置条件。

#### Scenario: All upgrade checks complete

- **WHEN** 全部本地必需检查成功，交付说明明确真实云端服务未验证且未执行部署
- **THEN** 可将本次代码升级与本地验证标记完成，不能宣称云端集成验证或生产升级已经完成

#### Scenario: Cloud integration is outside the execution scope

- **WHEN** 交付本地验证记录
- **THEN** 明确记录未连接真实 RDS / Tair、未执行数据库迁移及 ECS 部署，不将 SQLite、测试替身、离线 SQL 或本地发布的结果表述为云端验证通过

