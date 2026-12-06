# 本地运行

## 当前配置

开发配置文件为 `host/Sirloin.HttpApi.Host/appsettings.Development.json`，对应环境名 `Development`。

| 项目 | 本地配置 |
| --- | --- |
| MySQL | `127.0.0.1:3306`，数据库 `sirloin`，用户 `root`，无密码 |
| Redis | `127.0.0.1:6379`，无密码 |
| HTTP | `http://localhost:44370` |
| Swagger | `http://localhost:44370/swagger` |
| 开发管理员邮箱 | `admin@sirloin.local` |
| 开发管理员密码 | `sirloin-dev` |

开发环境的密钥、可选 secrets 和日志放在宿主项目下 `.local/`，已加入 Git 忽略规则。非开发环境保留原系统配置路径。开发配置不会连接生产 RDS 或 Tair。

## 启动

从仓库根目录运行：

```sh
dotnet run --project host/Sirloin.HttpApi.Host/Sirloin.HttpApi.Host.csproj --launch-profile Console
```

`Console` 启动配置设置 `ASPNETCORE_ENVIRONMENT=Development`，自动加载开发 JSON。运行后打开 Swagger。

本次已在本机生成开发 RSA 密钥；如在新检出目录首次运行，且尚无密钥，可以运行：

```sh
mkdir -p host/Sirloin.HttpApi.Host/.local
if [ ! -f host/Sirloin.HttpApi.Host/.local/private_pkcs8.pem ]; then
  openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out host/Sirloin.HttpApi.Host/.local/private_pkcs8.pem
fi
if [ ! -f host/Sirloin.HttpApi.Host/.local/public.pem ]; then
  openssl pkey -in host/Sirloin.HttpApi.Host/.local/private_pkcs8.pem -pubout -out host/Sirloin.HttpApi.Host/.local/public.pem
fi
chmod 600 host/Sirloin.HttpApi.Host/.local/private_pkcs8.pem
```

私钥不提交到仓库。日志位于 `.local/logs/`，文件名按 Serilog 的小时滚动规则生成。

## 数据库迁移

本次已将全部 5 个原 EF Migration 应用到本机 `sirloin`，共创建 7 张业务表和 `__EFMigrationsHistory` 表。重复运行迁移命令已确认数据库为最新状态。

以后如需应用新增迁移，从仓库根目录执行：

```sh
dotnet tool restore
DOTNET_ENVIRONMENT=Development ASPNETCORE_ENVIRONMENT=Development \
  dotnet ef database update --project host/Sirloin.HttpApi.Host
```

设计时工厂现在也会加载当前环境的 JSON 文件。环境变量和 `--` 之后的配置参数仍可覆盖文件中的连接设置。

原有 `ExternalId` 空值约束差异仍保留，本次仅应用现有迁移，没有新增迁移或改变该约束。历史迁移的字符集、排序规则及降序索引由既有兼容层保留。

## 管理员登录

1. 在 Swagger 的 Admin API 中调用 `POST /admin-api/sessions`：

   ```json
   {
     "emailAddress": "admin@sirloin.local",
     "password": "sirloin-dev"
   }
   ```

2. 从运行终端或 `.local/logs/` 查看开发验证码。现有开发邮件逻辑将验证码写入日志，不连接 SMTP。
3. 使用返回的会话 `id` 调用 `POST /admin-api/sessions/{id}/verification`：

   ```json
   {
     "verifyCode": "日志中的六位验证码"
   }
   ```

4. 验证成功后，将响应中的 `token` 填入 Swagger 的 Authorize 输入框，无需添加 `Bearer ` 前缀。可调用 `GET /admin-api/my/session` 检查认证。

## 本次验证

- 本机 MySQL / Redis 连通性检查通过；数据库只使用 `127.0.0.1` 上的 `sirloin`。
- 5 个迁移全部应用，重复执行不再应用任何迁移。
- `/health`、User API Swagger 和 Admin API Swagger 均返回 HTTP 200。
- 真实管理员会话创建、验证码验证、JWT 签发及认证后会话查询均返回 HTTP 200，验证产生一条本地管理员会话记录。
- Debug 构建成功，17 项 Release 回归测试全部通过。映射回归现已使用应用服务实际依赖的 `IObjectMapper<SirloinApplicationModule>`，补齐了模块专用 Mapperly 注册。
- 未操作任何云端服务；本机联调结果不代表生产 RDS / Tair 的集成验证。

如果本机工具报 x86_64 / arm64 的 .NET 加载错误，检查 `command -v dotnet`。本机可用的 .NET 10 入口为 `/opt/homebrew/bin/dotnet`，不要误用 `/usr/local/share/dotnet` 中另一套不兼容安装。
