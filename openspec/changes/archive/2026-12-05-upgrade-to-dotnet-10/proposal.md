## Why

Sirloin 当前 12 个 C# 项目均以 `net9.0` 为目标，使用 ABP 9.2.1、ASP.NET Core / EF Core 9 系列依赖。需要将代码、开发工具与发布产物升级到 .NET 10，兼容现有 Aliyun ECS、Aliyun RDS MySQL 8.0 和 Aliyun Tair 环境；本次不执行部署。

## What Changes

- **BREAKING**：所有 `src/`、`host/`、`test/` 项目统一使用 `net10.0`；新增 SDK 选择配置，开发与构建环境需要 .NET 10 SDK，并在说明中记录发布产物的运行时要求。
- 将 ABP 依赖统一升级到支持 .NET 10 的同一稳定 10.x 版本，联动选择兼容的 ASP.NET Core、EF Core、MySQL / SQLite Provider、Serilog 和测试工具版本；实施时记录确切版本及还原结果。
- 核查 ABP 9.2 → 9.3 → 10.x 路径中的 MySQL Provider 变化，适配运行时配置、设计时 DbContext 工厂及迁移代码，目标数据库保持 RDS MySQL 8.0；设计时检查及 SQL 生成不依赖本地数据库连接。
- 保持现有业务 API、JWT 认证、JSON 多态数据格式及 RDS / Tair 配置约定，补充不依赖外部服务的回归测试和本地发布验证。
- 将本地实现验收与未执行的云端集成检查明确区分；不要求安装 Docker、MySQL 或 Redis，不连接生产服务，不执行 ECS 部署或数据库迁移。

## Capabilities

### New Capabilities

- `dotnet-10-platform`: 规定 .NET 10 项目与依赖一致性、HTTP 与持久化兼容性、面向现有阿里云环境的发布产物和本地验收标准。

### Modified Capabilities

无。仓库当前没有既有 `openspec/specs/` 规格；本次新增平台升级规格，不改变业务能力需求。

## Impact

- 涉及全部 12 个 `.csproj`、`common.props`、SDK / EF 工具配置、HTTP API 宿主初始化、Swagger 与 EF Core 配置，以及必要的测试和文档。
- 重点风险是 MySQL Provider 与迁移历史兼容性、AutoMapper 依赖及使用条件、Swagger / OpenAPI API 变更和 Fody 构建集成。
- 当前本机没有 Docker、MySQL 或 Redis；本地验证使用 SQLite、必要的测试替身和离线设计时检查。真实 RDS / Tair 兼容性未经云端验证的部分须明确说明，不能以本地测试结果代替。
- ECS、RDS MySQL 8.0 和 Tair 是现有环境约束；不修改云端资源、网络或运行时，不执行部署或迁移。Dockerfile、Compose 与 `database/` 部署模板不在本次修改及验收范围。
- 不引入业务功能、数据库引擎替换或认证方案重构；仅在模型差异确有需要时生成可审查的迁移文件与 SQL，不执行到数据库。
