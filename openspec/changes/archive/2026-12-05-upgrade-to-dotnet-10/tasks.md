## 1. 基线与依赖方案

- [x] 1.1 清点全部 12 个项目、现有直接及传递依赖和配置前提；记录生产使用 ECS / RDS MySQL 8.0 / Tair、本机无 Docker / MySQL / Redis 且本次不部署的边界，记录 .NET 9 基线结果或环境限制。
- [x] 1.2 核查 ABP 9.3、目标 ABP 10.x、ASP.NET Core 10 和 EF Core 10 迁移说明，记录与本项目相关的破坏性变化。
- [x] 1.3 查询 NuGet 并验证同一稳定 ABP 10.x、EF Core 10、MySQL / SQLite Provider 和 EF 工具版本范围；记录确切候选版本及 MySQL Provider 选择，不能得到稳定组合时记录阻塞并修订方案。
- [x] 1.4 核查目标 AutoMapper 集成和使用条件，确定保留 profiles 或迁移 Mapperly 的方案；记录 Fody、Serilog、JWT 和测试工具是否需要兼容性升级。

## 2. 框架与依赖升级

- [x] 2.1 将 `src/`、`host/`、`test/` 的全部 12 个项目改为 `net10.0`，新增稳定 .NET 10 SDK 选择规则，验证本机 SDK 选择并静态核对 .NET 9 不满足规则（本机无 SDK 9）。
- [x] 2.2 按已验证版本统一更新 ABP、ASP.NET Core / Extensions、EF Core、数据库 Provider 及必要工具依赖；新增兼容的本地 `dotnet-ef` 工具清单。
- [x] 2.3 在 .NET 10 SDK 下还原全部项目并检查依赖图，解决降级、版本冲突及目标框架不兼容问题，记录最终确切版本。
- [x] 2.4 执行 Release 构建并解决编译、Fody 编织和分析器兼容问题；单独构建未列入解决方案的 `Sirloin.Host.Shared`。

## 3. 宿主与持久化适配

- [x] 3.1 适配选定 MySQL Provider 的运行时配置与设计时 DbContext 工厂，面向 MySQL 8.0 配置 Provider 并支持离线 EF 检查，移除设计时自动连接探测依赖，确保日志不泄露连接凭据。
- [x] 3.2 验证历史迁移与快照在目标 Provider 下编译，检查模型差异及迁移 SQL；仅为已审查的必要差异追加迁移，保留既有迁移历史。
- [x] 3.3 适配 ABP 宿主初始化、Serilog、Swagger / OpenAPI API 和必要对象映射代码，保留原 API 分组、Bearer 安全定义及 JSON 多态约定。
- [x] 3.4 为本地测试准备临时 RSA 密钥、SQLite 和必要的外部依赖测试替身，隔离测试宿主的外部连接，保留生产环境 Tair 实现与配置约定。
- [x] 3.5 检查 Tair 客户端依赖与缓存、Data Protection、分布式锁服务注册，记录兼容性变化，不创建到真实实例的连接。

## 4. 回归验证

- [x] 4.1 补充并运行账户、用户、会话、排班及嵌套条目映射回归和多态 JSON 往返测试，确认字段及类型与升级前一致。
- [x] 4.2 在无需外部服务的测试宿主中验证有效 JWT 认证及缺失、过期、错误签名 JWT 拒绝行为，验证两份 Swagger JSON 及 `/health` 响应。
- [x] 4.3 运行 `dotnet test Sirloin.sln -c Release`，记录实际发现、通过、失败和跳过的测试数量；解决升级引发的失败，模板空测试不能代替新增回归。
- [x] 4.4 离线检查 MySQL 8.0 设计时模型与完整迁移链 SQL 生成，不连接数据库或执行 SQL；在 SQLite 中验证代表性持久化操作，并明确其不能代替 RDS 回归。
- [x] 4.5 执行 `dotnet publish host/Sirloin.HttpApi.Host/Sirloin.HttpApi.Host.csproj -c Release`，检查 `sirloin.dll`、运行时配置和依赖清单，不要求启动依赖云端连接的实际发布宿主。

## 5. 本地交付与验证说明

- [x] 5.1 更新开发说明，列出 SDK、本地 EF 工具、还原、构建、测试、离线迁移 SQL 生成与发布命令，确保本地流程无需 Docker / MySQL / Redis。
- [x] 5.2 记录面向 ECS / RDS MySQL 8.0 / Tair 的运行时要求、现有端口及配置 / 密钥 / 日志路径约定，不假设未核实的 ECS 系统、CPU 架构或进程托管方式，不执行部署。
- [x] 5.3 明确 Dockerfile、Compose 与旧数据库模板的遗留状态及本次不修改、不验收的范围，给出当前宿主的准确本地发布入口。
- [x] 5.4 汇总确切依赖版本、全部本地必需检查命令、结果和测试数量；本地检查未通过或未执行的任务保持未完成。
- [x] 5.5 单独列出本次未执行的真实 RDS 迁移 / 旧数据回归、Tair 功能和 ECS 启动检查，明确本地实现完成不代表云端验证通过或已部署；这些云端检查不作为本次执行任务。
