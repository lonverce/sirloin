## Context

仓库是 ABP 分层后端，包含 6 个 `src/` 项目、2 个 `host/` 项目和 4 个 `test/` 项目，均为 `net9.0`。`Sirloin.sln` 包含其中 11 个项目；`Sirloin.Host.Shared` 未列入解决方案，验证时需要单独覆盖。

主要依赖为 ABP 9.2.1、Microsoft ASP.NET Core / EF Core 9.0.4、Serilog.AspNetCore 9.0.0，公共构建导入 Fody 6.5.3 / ConfigureAwait.Fody 3.3.1。应用层使用 AutoMapper，宿主有自定义 Swagger 分组、安全定义和 JSON 多态处理。

运行时通过 ABP `UseMySQL()` 访问 MySQL，设计时工厂直接调用 Pomelo 的 `UseMySql(..., ServerVersion.AutoDetect(...))`。既有迁移与模型快照包含 MySQL Provider 扩展调用。测试使用 SQLite，但目前主要是模板示例，不能凭模板测试成功推断业务或 MySQL 兼容。

用户已明确：生产环境在 Aliyun ECS 运行，数据库为 Aliyun RDS MySQL 8.0，缓存及相关 Redis 集成为 Aliyun Tair。本机没有 Docker、MySQL 或 Redis。本次仅升级代码并进行本地验证，无需部署，不连接或操作生产服务。

宿主启动需要外部 secrets 文件、RSA 密钥和 Redis；迁移工厂读取当前目录的 `appsettings.json`，且使用 `ServerVersion.AutoDetect`。本地测试需要使用测试密钥、SQLite 和必要的测试替身；设计时 MySQL 版本配置需要支持离线检查，不得依赖连接 RDS 自动探测。真实凭据不得写入仓库或输出到验证日志。

宿主 Dockerfile 使用失效的 `/src/templates/service/...` 路径，入口 `Sirloin.HttpApi.Host.dll` 与项目实际 `AssemblyName=sirloin` 不一致。Compose 与 `database/Dockerfile` 仍是 SQL Server / IdentityServer 模板，引用不存在的项目。

实施环境 SDK 已核实为 10.0.107，只有 .NET 10 SDK / Runtime，未运行 .NET 9 基线测试。Docker 文件仅是遗留仓库内容，不代表生产部署方式，也不作为本次升级验收入口。实施结果及已知限制见 `validation.md`。

## Goals / Non-Goals

**Goals:**

- 让全部项目在 .NET 10 SDK 下完成依赖还原、Release 构建、测试和宿主发布。
- 为 ABP、EF Core、数据库 Provider 与运行库建立可验证的稳定依赖组合。
- 维持现有接口、鉴权、对象映射、数据格式及 MySQL 数据兼容性。
- 生成 .NET 10 宿主发布产物并完成离线验证，保持现有 ECS / RDS MySQL 8.0 / Tair 配置兼容。
- 在无 Docker、MySQL 和 Redis 的本机完成还原、构建、测试、发布与设计时检查，清晰记录云端集成验证限制。

**Non-Goals:**

- 不扩展排班、账户、会话等业务功能，不迁移到其他数据库引擎。
- 不安装 Docker、MySQL 或 Redis，不修复 Dockerfile、Compose 或旧数据库部署模板。
- 不执行任何 ECS 部署、远程运行时安装、服务重启、RDS 迁移或 Tair 操作。
- 不为升级启用 Native AOT、裁剪、单文件发布或测试框架大版本重构。
- 不批量更新无关依赖，不因框架升级重写既有数据库迁移历史。

## Decisions

### 1. 统一升级目标框架与 SDK

全部 12 个项目改为 `net10.0`，不保留多目标编译。新增 `global.json`，使用 .NET 10 的稳定 SDK 基线（例如 `10.0.100`）、`rollForward: latestFeature`、`allowPrerelease: false`，兼容本机 10.0.107 和同一主次版本较新的稳定 SDK。保持现有项目导入方式，避免顺带引入依赖集中管理重构。

只修改 TFM 而保留整套旧框架依赖会降低变更量，但不能满足本次一致升级和可维护性目标，因此不采用。

### 2. 在实施的第一阶段锁定稳定依赖组合

全部 `Volo.Abp.*` 使用同一经验证的稳定 10.x 版本；Microsoft ASP.NET Core / Extensions 引用进入兼容的 10.0.x 系列。EF Core 运行时、设计时工具、Proxies、SQLite 和 MySQL Provider 必须满足同一 EF Core 主版本约束，目标为 EF Core 10。

实施选定 ABP 10.7.1、ASP.NET Core 显式依赖 10.0.12、宿主 EF Core / Design / dotnet-ef 10.0.12、Oracle MySql.EntityFrameworkCore 10.0.12。SQLite 使用 ABP 所依赖的 10.0.11，与测试 EF Core 10.0.12 同属兼容的 EF Core 10 系列。实际还原无降级或冲突，确切版本及漏洞扫描结果见验证记录。

实施时先核查 NuGet 包的实际发布状态、依赖范围及 ABP 对应版本迁移指南，记录确切版本后再修改源码。Fody、ConfigureAwait.Fody、Serilog、JWT、测试 SDK 等仅在兼容性或构建证据要求时升级。使用仓库本地 EF 工具清单约束 `dotnet-ef`，不依赖开发者的全局工具版本。

ABP 10.0 发布时的指南指出 MySQL Provider 支持存在限制；该提示不能代表实施时的最新包状态，必须重新核实。如果无法得到兼容 EF Core 10 的稳定 MySQL 组合，停止该实现路径并记录阻塞，不擅自使用预览 Provider、替换数据库或将 EF Core 9 混入目标依赖图。

### 3. 把 MySQL Provider 视为显式迁移决策

优先选择目标 ABP 稳定版本支持的 MySQL Provider，并核对 ABP 9.3 的默认 Provider 切换。根据最终 Provider 同时适配宿主、设计时工厂、模型快照及必要的兼容引用；不能只修运行时 `UseMySQL()`。

保留历史迁移文件。若旧迁移中的 Pomelo 扩展无法在目标组合下编译，先评估官方兼容路径；没有可验证方案时，记录具体冲突并修订设计，不直接重生成迁移历史。以 MySQL 8.0 为目标离线检查设计时 DbContext、模型差异及完整迁移链的 SQL 生成；必要的新迁移必须单独审查，纯 Provider 注解变化不能直接当成业务结构变更。

设计时采用 Oracle 的 `UseMySQL(connectionString)`，该配置不需要 Pomelo 的服务器版本自动探测，已在不可用的本地端口上完成离线模型与 SQL 检查。运行时继续读取既有 RDS 连接配置，不硬编码云端地址或凭据。

历史快照的 `AutoIncrementColumns` 调用通过同命名空间的兼容入口映射到 Oracle 的默认自增策略；设计时替换迁移程序集服务，转换 5 个旧迁移的字符集、排序规则和降序索引操作，保留实际迁移类型与 ID。适配层不修改原迁移文件，且通过 SQL 语义断言覆盖。该服务继承 EF 内部实现并依赖其操作列表约定，版本更新时须重新验证。

离线比较发现只有升级前已存在的 `ExternalId` 空值约束差异：旧快照允许 NULL，原实体为必填字符串。本次不新增迁移或调整业务模型，回归测试明确锁定该已知差异，说明中记录模型检查命令的预期非零退出码。

若 NuGet 依赖允许，保留 Pomelo 的替代方案可以减少迁移代码变化；但仍必须满足稳定版本与 EF Core 主版本一致要求。SQLite 测试和离线 SQL 检查不证明真实 RDS 执行兼容性；此限制记录在交付说明中，真实数据库迁移与数据回归不在本次执行范围。

### 4. 以现有 API 与映射行为作为回归基准

保留路由、DTO、认证方案、JWT 声明和多态判别字段，适配目标版本引入的 Swagger / OpenAPI API 差异。验证 `user-api` / `admin-api` 文档仍可生成且保留 Bearer 安全定义。

目标 ABP 的 AutoMapper 集成仍依赖存在 NuGet 高危漏洞提示的 AutoMapper 14.0.0，因此采用 Mapperly 备选方案，使用 `Volo.Abp.Mapperly` 10.7.1 和 Riok.Mapperly 4.3.1。移除旧 profile，生成等价的 10 组源 / DTO 映射，并显式处理 `GetRole()` 和 `GetStaffs()` 计算值。账户、用户、会话、排班、多态 JSON 及嵌套条目的回归测试已通过，未引入其他映射方案或商业映射依赖。

新增有业务含义且不依赖外部服务的回归验证，覆盖 JWT 通过及拒绝、关键实体映射、排班多态 JSON 往返和 SQLite 持久化读写。通过测试专用配置或测试宿主替换外部连接，测试使用临时 RSA 密钥；替换范围只限测试，不将生产环境的 Tair 缓存、Data Protection 密钥持久化或分布式锁改为内存实现。现有仅返回 `Task.CompletedTask` 的示例不作为覆盖证据。

Tair 继续使用既有 `Redis:Configuration` 与客户端集成路径。升级涉及的客户端版本、连接选项、缓存、Data Protection 和分布式锁注册需要静态检查及隔离测试；不假定具体 Tair 版本、实例架构或 TLS 配置，不创建到真实实例的测试连接。

### 5. 交付本地发布产物，保留现有 ECS 部署方式

以 `host/Sirloin.HttpApi.Host/Sirloin.HttpApi.Host.csproj` 为发布入口，运行本地 Release 发布并检查实际输出 `sirloin.dll`、运行时配置及依赖清单。交付源码、升级说明和验证记录，不上传 ECS、不启动或重启远程服务。

保留宿主现有端口、secrets、RSA 密钥及日志路径约定，使用测试宿主检查 `/health`、认证和 Swagger。真实发布宿主依赖 RDS / Tair，无法在当前环境中验证真实启动；必须区分测试宿主启动成功、本地发布成功和生产运行成功。

ECS 的操作系统、CPU 架构、进程托管方式和现有发布模式尚未核实，不默认生产环境使用 Linux、systemd、容器或特定 RID，不额外引入部署脚本。说明中注明 .NET 10 发布产物要求，目标特定产物如后续需要再按实际环境生成。旧 Dockerfile、Compose 和数据库部署工具不在本次修改范围，文档说明其遗留状态。

## Risks / Trade-offs

- [稳定 MySQL Provider 组合不存在或受版本范围限制] → 第一阶段设置依赖验证门槛；无法满足时记录阻塞并修订提案，不能以单纯编译成功绕过。
- [Provider 切换引起迁移编译失败、SQL 或类型映射变化] → 检查运行时配置、离线模型和完整迁移 SQL；说明真实 RDS 执行与旧数据回归未验证，不连接生产库。
- [AutoMapper 升级改变使用条件或映射行为] → 先核查实际依赖；必要时明确映射迁移决策，并运行业务映射回归。
- [Fody 编织器不兼容 .NET 10 生成程序集] → 以实际 Release 构建及异步代码测试为依据做最小升级，不直接删除编织行为。
- [现有测试覆盖不足] → 补充不依赖云端服务的针对性测试，报告实际测试数量及剩余限制。
- [本机无 Docker、MySQL 和 Redis] → 本地验收采用构建、隔离测试、发布和离线设计时检查；不将云端集成检查作为本次完成条件，也不宣称已经验证。
- [Tair 实际运行行为无法本地复现] → 保留原连接与功能配置，记录客户端变化及缓存、密钥持久化、分布式锁的云端验证限制。
- [ECS 系统、架构及托管方式未知] → 本次仅验证通用发布产物，不假设部署命令、RID 或远程运行结果。
- [旧部署模板仍可能误导使用者] → 文档提供当前宿主的准确本地构建与发布命令，显式标记遗留文件状态。

## Migration Plan

1. 记录升级前的依赖及接口基准；在具备 .NET 9 SDK 的环境运行基线构建测试，若环境不可用则如实记录限制。
2. 核实并记录 .NET 10 / ABP / EF Core / MySQL 的稳定版本组合及映射方案。
3. 更新 TFM、SDK、工具和依赖，适配宿主、Swagger、对象映射与数据库兼容代码。
4. 运行 Release 构建、独立项目构建、无需外部服务的测试和宿主发布，完成 MySQL 8.0 离线模型与迁移 SQL 检查。
5. 使用测试宿主验证健康检查、JWT 与 Swagger，检查 Tair 配置和服务注册兼容性，不连接云端实例。
6. 交付源码、发布验证结果、必要的未执行迁移文件 / SQL 和验证说明；本次到此完成，不执行部署。
7. 说明中单独列出未来真实环境仍需核实的 RDS 迁移、旧数据、Tair 功能及 ECS 启动检查，不将其列为本次必须执行的任务。若后续另行安排发布，回退须基于原发布包、配置和数据库兼容性评估，本次不操作任何远程资源。

## Open Questions

- 已解决：稳定依赖组合、Mapperly 选择、旧迁移编译及离线 SQL 生成，结果见上述决策与验证记录；真实 RDS 执行效果在本次之外。
- `ExternalId` 的既有空值约束差异后续如需处理，需单独确认实际数据与期望业务约束，本次不变更。
- ECS 的具体系统、架构和发布模式，以及 Tair 的具体版本与连接特性尚未核实；本次不依赖这些信息完成代码升级与本地验证，仅在说明中记录未知项及验证边界。

## References

- [Microsoft：ASP.NET Core 9 → 10 迁移指南](https://learn.microsoft.com/en-us/aspnet/core/migration/90-to-100?view=aspnetcore-10.0)：SDK、TFM 和框架依赖升级路径。
- [ABP 9.3 迁移指南](https://abp.io/docs/10.0/release-info/migration-guides/abp-9-3)：默认 MySQL Provider 变更。
- [ABP 10.0 迁移指南](https://abp.io/docs/10.0/release-info/migration-guides/abp-10-0)：.NET 10 基线、发布时 MySQL 兼容性限制以及对象映射集成变化；当前包支持状态需在实施时另行核实。
- [EF Core 10 兼容性变化](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/breaking-changes)：检查查询、工具与数据库相关行为差异。
