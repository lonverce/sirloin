# .NET 10 开发与升级说明

本次交付覆盖代码升级、本地构建、测试、离线 EF 检查与发布产物验证。生产环境仍为 Aliyun ECS、Aliyun RDS MySQL 8.0 和 Aliyun Tair；本次未连接这些服务，也未部署或执行数据库迁移。

## 工具与依赖

安装稳定 .NET 10 SDK。`global.json` 使用 `10.0.100` 基线和 `latestFeature`，接受同一 `10.0` 系列兼容稳定 SDK，不接受 .NET 9 或预览 SDK。本次使用 SDK 10.0.107 / macOS arm64 验证。

| 组件 | 升级后的版本 / 选择 |
| --- | --- |
| 全部 12 个项目 | `net10.0` |
| 全部 ABP 包 | 10.7.1 |
| ASP.NET Core 显式包引用 | 10.0.12 |
| 宿主 EF Core / 本地 dotnet-ef / Design | 10.0.12 |
| Oracle MySql.EntityFrameworkCore | 10.0.12，MySql.Data 26.10.0 |
| 测试 SQLite Provider | 10.0.11，兼容 EF Core 10.0.12 |
| 对象映射 | Volo.Abp.Mapperly 10.7.1 / Riok.Mapperly 4.3.1 |
| Swashbuckle / Microsoft.OpenApi | 10.2.3 / 2.7.5 |
| Serilog.AspNetCore | 10.0.0 |
| JWT / IdentityModel Tokens | 8.19.2 |
| MailKit | 4.17.0 |
| PKCS / 测试 XML 加密依赖 | 10.0.13 |
| StackExchange.Redis | 2.7.33，继续沿用 ABP 依赖 |
| Fody / ConfigureAwait.Fody | 保留 6.5.3 / 3.3.1，Release 构建已验证 |
| Microsoft.NET.Test.Sdk / xUnit | 保留 17.13.0 / 2.9.3，测试发现及执行已验证 |

ABP 的 AutoMapper 集成仍依赖 AutoMapper 14.0.0，NuGet 还原报告了该版本的高危漏洞，因此采用提案中的 Mapperly 方案。生成的映射显式保留 `GetRole()` 与 `GetStaffs()` 的结果，覆盖账户、用户、会话、排班和嵌套条目。邮件与加密相关依赖也根据实际还原诊断升级到修复版本，没有关闭 NuGet 审计。

## 本地构建、测试与发布

以下命令从仓库根目录运行，无需 Docker、MySQL、Redis 或生产凭据：

```sh
dotnet --version
dotnet tool restore
dotnet restore Sirloin.sln --disable-parallel
dotnet build Sirloin.sln -c Release --no-restore
dotnet build host/Sirloin.Host.Shared/Sirloin.Host.Shared.csproj -c Release
dotnet test Sirloin.sln -c Release --no-restore
dotnet publish host/Sirloin.HttpApi.Host/Sirloin.HttpApi.Host.csproj -c Release --no-restore -o artifacts/publish
```

解决方案包含 11 个项目，`Sirloin.Host.Shared` 需要单独构建。发布输出为 `artifacts/publish/`，入口为 `sirloin.dll`，同时包含 `sirloin.runtimeconfig.json` 与 `sirloin.deps.json`。这里的 publish 仅生成本地文件，不上传或部署。

本地发布是依赖运行时的通用产物，未指定 ECS 的 RID 或生成自带运行时的目标包。真实 ECS 的操作系统、架构、运行时安装及进程托管方式未核实；后续运行产物需要适合该环境的 ASP.NET Core 10 运行时。本次不安装远程运行时或生成服务管理脚本。

测试包含映射与多态 JSON、JWT 成功 / 拒绝及角色隔离、真实 HTTP 控制器、Swagger、健康检查、SQLite 持久化与用户数据过滤、MySQL 离线模型和迁移 SQL。HTTP 测试只在测试模块中替换缓存、Data Protection 与业务查询服务，生产模块仍使用 Tair 对应的 Redis 集成。测试清空宿主配置源，使用临时 RSA 密钥，不读取真实连接配置。

## MySQL 8.0 离线设计时检查

ABP 9.3 起默认 MySQL Provider 改为 Oracle。本次采用目标 ABP 支持的稳定 Oracle Provider，不同时加载 EF Core 9 的 Pomelo。Oracle `UseMySQL` 不需要 Pomelo 的 `ServerVersion.AutoDetect`；设计时工厂从可选 `appsettings.json`、环境变量及命令行配置读取连接串，不自动探测服务器，也不打印连接串。

使用不可用的本地端口与占位凭据即可验证模型和生成 SQL，下面的命令不会执行 SQL：

```sh
mkdir -p artifacts
ConnectionStrings__Sirloin='Server=127.0.0.1;Port=1;Database=sirloin_offline;User=offline;Password=offline' \
  dotnet ef migrations script --project host/Sirloin.HttpApi.Host --configuration Release --no-build --output artifacts/migrations.sql

ConnectionStrings__Sirloin='Server=127.0.0.1;Port=1;Database=sirloin_offline;User=offline;Password=offline' \
  dotnet ef migrations has-pending-model-changes --project host/Sirloin.HttpApi.Host --configuration Release --no-build
```

5 个原迁移文件及其 ID 保持原样。仅为历史快照添加默认自增策略兼容入口，并通过设计时迁移程序集适配器保留旧 Pomelo 操作的 `utf8mb4`、`ascii_general_ci` 和降序索引语义。适配器只处理截至 `20251008132039_AddDisabledFieldOnArrangement` 的原迁移，不改写新的迁移。该适配涉及 EF 内部程序集服务与操作列表约定；以后升级 EF 时必须运行离线 SQL 回归测试。

生成的完整脚本用于审查，不意味着可以直接用于已有 RDS。真实数据库的版本细节、权限、数据与迁移执行均未验证，本次也没有执行 `database update`。

### 已有模型差异

`has-pending-model-changes` 当前返回退出码 1：原快照中的 `SirloinArrangementBaseItems.ExternalId` 允许 NULL，但升级前已经存在的实体属性是必填字符串。离线模型比较确认只有这一处空值约束差异，没有发现 Provider 切换新增的表结构差异。

本次不改变这一业务约束，也不为它自动新增迁移或修改历史快照。回归测试明确断言该已知差异。如果后续单独处理，需要先检查真实 RDS 是否有 NULL 数据，再决定调整模型或生成迁移。

## 现有运行配置约定

继续使用 `ConnectionStrings:Sirloin` 连接 RDS，使用 `Redis:Configuration` 配置 Tair；保留缓存前缀 `Sirloin:`、Data Protection 应用名 `Sirloin` 与键 `Sirloin-Protection-Keys`、分布式锁前缀 `Sirloin`。Tair 的具体版本、实例架构、TLS 与认证参数未核实，不硬编码或推测。

既有宿主路径保持如下：

| 环境 | secrets / RSA 密钥目录 | 日志文件 |
| --- | --- | --- |
| Windows | `C:\ProgramData\Sirloin`（由系统 CommonApplicationData 决定） | 配置目录下 `Logs/log.txt` |
| 非 Windows | `/etc/sirloin/` | `/var/log/sirloin/log.txt` |

所需文件仍为 `appsettings.secrets.json`、`public.pem`、`private_pkcs8.pem`。端口沿用现有配置；开发启动配置为 `http://localhost:44370`，本次不调整 ECS 的监听或转发规则。

仓库中的 Dockerfile、Compose 及 `database/` SQL Server / IdentityServer 模板有失效路径和配置，不代表当前 ECS 部署方式，本次未修改、构建或验收。

## 验证边界

本地验证不等于真实云端集成成功。未验证事项包括：ECS 实际启动与运行环境、RDS 的完整迁移执行和已有数据读写、Tair 的缓存 / 密钥持久化 / 分布式锁行为。未来如另行安排发布，应针对真实环境核实这些事项；它们不属于本次执行任务。

本次详细命令、结果和数量见 [验证记录](../openspec/changes/archive/2026-12-05-upgrade-to-dotnet-10/validation.md)。

## 参考

- [ASP.NET Core 9 → 10](https://learn.microsoft.com/en-us/aspnet/core/migration/90-to-100?view=aspnetcore-10.0)
- [ABP 9.3 MySQL Provider 切换](https://abp.io/docs/10.0/release-info/migration-guides/abp-9-3)
- [ABP 10 迁移指南](https://abp.io/docs/10.0/release-info/migration-guides/abp-10-0)
- [ABP AutoMapper → Mapperly](https://abp.io/docs/10.0/release-info/migration-guides/automapper-to-mapperly)
- [PKCS 修复版本说明](https://github.com/advisories/GHSA-846f-f764-76mx)
- [XML 加密依赖修复版本说明](https://github.com/advisories/GHSA-r955-8q5j-3h83)
