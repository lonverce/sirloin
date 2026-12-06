# .NET 10 升级验证记录

日期：2026-12-05（Asia/Shanghai）。范围：代码升级与本地验证，不部署。

## 环境与基线

- 本机 macOS arm64，SDK 10.0.107，运行时 Microsoft.NETCore.App / Microsoft.AspNetCore.App 10.0.7。
- 本机没有 Docker、MySQL 或 Redis；未连接生产 ECS、RDS 或 Tair。
- 原仓库实际为 12 个 `.csproj`，解决方案包含 11 个，提案最初的 13 / 12 计数已更正。
- 升级前目标为 net9.0、ABP 9.2.1、主要 Microsoft 包 9.0.4。由于本机没有 .NET 9 SDK / Runtime，没有运行完整旧版本基线构建和测试；不声称获得升级前测试对比结果。
- `global.json` 的稳定 10.0 SDK 基线及 `latestFeature` 策略已核对，本机 `dotnet --version` 返回 10.0.107。规则不允许选择 9.x SDK；本机没有 9.x SDK，因此没有实际运行“仅安装 .NET 9”环境的负例。

## 命令与结果

| 检查 | 命令 / 方法 | 结果 |
| --- | --- | --- |
| 工具还原 | `dotnet tool restore` | 通过，dotnet-ef 10.0.12 |
| 解决方案还原 | `dotnet restore Sirloin.sln --disable-parallel` | 通过，11 个项目，无版本冲突或降级 |
| Release 构建 | `dotnet build Sirloin.sln -c Release --no-restore` 及后续测试构建 | 通过 |
| 额外项目 | `dotnet build host/Sirloin.Host.Shared/Sirloin.Host.Shared.csproj -c Release` | 通过，覆盖第 12 个项目 |
| 完整测试 | `dotnet test Sirloin.sln -c Release --no-restore --logger 'trx;LogFileName=upgrade.trx'` | 17 项通过，0 失败，0 跳过 |
| 发布 | `dotnet publish host/Sirloin.HttpApi.Host/Sirloin.HttpApi.Host.csproj -c Release --no-restore -o artifacts/publish` | 通过 |
| 发布文件检查 | 检查 sirloin.dll、sirloin.runtimeconfig.json、sirloin.deps.json | 文件存在，TFM 为 net10.0，框架为 .NET / ASP.NET Core 10 |
| 离线迁移 SQL | 占位连接串 + `dotnet ef migrations script --project host/Sirloin.HttpApi.Host --configuration Release --no-build` | 通过，包含全部 5 个原迁移及其 ID，未执行 SQL |
| 离线模型差异 | `dotnet ef migrations has-pending-model-changes`，同上参数 | 返回 1，检测到既有 ExternalId 空值差异；已针对性验证，见下文 |
| 包图检查 | `dotnet list Sirloin.sln package --include-transitive --format json --no-restore` | 全部直接 ABP 引用 10.7.1，无 Pomelo / AutoMapper；宿主及测试 EF Core 为 10.0.12 |
| NuGet 漏洞扫描 | `dotnet list Sirloin.sln package --vulnerable --include-transitive --no-restore` | 当前 NuGet 数据源未报告已知漏洞，不等于运行时或应用安全审计 |
| 变更格式 | `git diff --check` | 通过 |

本地发布文件位于被 Git 忽略的 `artifacts/publish/`；TRX 位于各测试项目的 `TestResults/`。命令的完整可重复示例见 `docs/dotnet-10-upgrade.md`。现有业务代码中的可空性警告未借本次升级扩展重构。

## 实际测试覆盖

| 测试程序集 / 类别 | 通过数量 | 内容 |
| --- | --- | --- |
| Application.Tests | 4 | 账户 / 用户 / 会话映射、排班和员工集合映射、多态排班更新 JSON、验证结果判别字段 |
| EntityFrameworkCore.Tests：HTTP | 8 | 健康检查、有效 JWT、缺少 / 过期 / 错误签名 JWT、角色隔离、两组 Swagger |
| EntityFrameworkCore.Tests：持久化 | 1 | SQLite 新增、读取、更新、员工 ExtraProperties 和条目往返、用户数据过滤启用 / 禁用 |
| EntityFrameworkCore.Tests：MySQL 离线 | 2 | 完整历史 SQL 及字符集 / 排序规则 / 降序索引语义、现有模型差异锁定 |
| EntityFrameworkCore.Tests：原模板示例 | 2 | 原有空示例，仅计入总数，不作为业务覆盖证据 |
| 合计 | 17 | 其中 15 项为本次新增的有效回归测试 |

`Domain.Tests` 和 `TestBase` 当前仅包含抽象测试基类，发现 0 项可执行测试；不是将它们视为通过了业务测试。实际结果为 Application.Tests 4 项、EntityFrameworkCore.Tests 13 项。

HTTP 验证使用真实宿主配置、控制器、JWT 中间件及 Swagger 设置，通过测试派生模块替换 Redis / Data Protection，并以查询服务替身避免访问 RDS。生产 Tair 的连接路径和服务实现保留。临时密钥在测试结束时清理，测试宿主清空默认配置源，未读取真实 secrets。

## 数据库兼容性结果

原 Provider 为 Pomelo，目标为 Oracle MySql.EntityFrameworkCore 10.0.12 / MySql.Data 26.10.0。稳定依赖范围已通过 NuGet 元数据核对和实际还原；未采用预览版本或 EF Core 9 Provider 混装。

全部 5 个原迁移及原快照文件未改写。新增兼容入口支持旧快照编译；设计时迁移程序集适配器在内存中翻译旧操作，SQL 回归明确验证：

- `utf8mb4` 数据库、表默认值及字符串列字符集仍被保留。
- GUID 列的 `ascii_general_ci` 排序规则仍被保留。
- CreationTime 降序索引仍带 `DESC`。
- 脚本包含原迁移 ID 和建表操作，不包含 DROP TABLE。

脚本和模型检查使用 `127.0.0.1:1` 的占位连接配置，无需连接数据库。未执行数据库升级、数据写入或迁移回退。

模型比较仅发现 `SirloinArrangementBaseItems.ExternalId` 的 nullable → required 差异。原快照标记 nullable，原实体已为 required string，这一不一致在平台升级前已存在。回归测试断言只有该差异；本次没有生成新迁移或更改业务空值约束。`has-pending-model-changes` 的退出码 1 为此发现的真实结果，未当成“无差异”通过。

## 依赖适配与变更说明

- 全部项目 net10.0；ABP 统一 10.7.1。详细版本表见开发说明。
- ABP 10 的数据过滤器新增 EntityTypeBuilder 参数，已适配并用用户资源隔离测试验证。
- OpenAPI 升级至 2.7.5，更新命名空间和安全方案引用，保留两组文档与 Bearer 配置。
- AutoMapper 14.0.0 的实际还原诊断提示高危漏洞，改用 Mapperly 并验证原计算属性与集合行为。
- JWT 显式依赖升级为 ABP 所需的 8.19.2，解决包降级冲突。
- MailKit 升级至 4.17.0；PKCS 和测试 XML 加密包固定 10.0.13，处理还原时报告的漏洞，没有屏蔽审计告警。
- Fody、ConfigureAwait.Fody、xUnit、测试 SDK 维持原版本，构建及测试已实际验证。

## 未执行事项与范围

未执行 ECS 上传、部署、运行时安装或服务重启；未连接 RDS / Tair，未验证实际 RDS 迁移 / 旧数据读写、Tair 缓存 / 密钥持久化 / 分布式锁，也未启动依赖这些服务的真实发布宿主。上述事项不属于本次本地实现完成条件，不能由本地测试结果推断已经通过。

Dockerfile、Compose 与旧 SQL Server / IdentityServer 数据库模板保持原样。本次也未安装 Docker 或数据库服务。未来若安排生产发布，需要另行核实 ECS 操作系统、架构、发布方式与运行时，以及 RDS 数据和 Tair 实例配置；本次不提供未经核实的远程操作命令。
