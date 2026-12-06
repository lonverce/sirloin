# 领域聚合根的 ABP Entity Cache 设计

## Context

当前领域层有四种 `AggregateRoot<Guid>`，EF Core 已为它们注册仓储。ABP 10.7.1 宿主已接入 Redis/Tair 并使用 `Sirloin:` 分布式缓存前缀。应用层已有 Mapperly 映射，排班详情仓储会包含基本班次、班次映射及其关联班次和休假项。员工名单由现有映射读取 `ExtraProperties` 中的 JSON。

## Goals / Non-Goals

让这四个聚合根的应用层只读主键查询使用 ABP Entity Cache。使用现有 Redis/Tair 和仓储，将缓存存储结构与 API DTO 解耦，保留 HTTP 契约、用户隔离与登录一致性。实现集中在按主键读取、必要的失效处理及回归验证。

## Decisions

### 注册与投影

在 `SirloinApplicationModule` 注册下表的 `IEntityCache<TCacheItem, Guid>`。CacheItem 在应用层实现项目中定义，只包含按 ID 查询所需字段，与应用契约中的 API DTO 分别定义。排班的基本班次、班次映射、休假项和员工名单各自使用独立的缓存嵌套类型，班次映射通过 `BaseItemId` 保留关联。缓存序列化只使用这些 CacheItem 类型。

在 `IObjectMapper<SirloinApplicationModule>` 的 Mapperly 上下文中配置两段映射。缓存未命中时，ABP 通过仓储加载领域实体并映射为 CacheItem 后回填。应用服务拿到 CacheItem 后，用 Mapperly 转为现有 API DTO 或读取当前流程所需字段。排班继续使用包含明细的仓储查询，员工名单由领域方法读取后映射，会话角色由 `GetRole()` 提取。CacheItem 各有独立的缓存命名空间，沿用宿主的 `Sirloin:` 前缀和 ABP Entity Cache 默认的 2 分钟绝对过期时间。

| 聚合根 | CacheItem | API DTO 映射目标 | 接入的应用层只读调用 |
| --- | --- | --- | --- |
| `SirloinAccount` | `SirloinAccountCacheItem` | `AccountDto` | `AccountAppService.GetAsync`、`UserAppService.GetAdminDetailAsync` 中按 `sirloinAccountId` 读取可空的关联账户 |
| `SirloinUser` | `SirloinUserCacheItem` | `UserDto`、`AdminUserDetailDto` 的用户资料字段 | `UserAppService.GetAsync`、`UserAppService.GetAdminDetailAsync`、`ArrangementAppService.ReloadAsync` 中读取用户资料、`WorkScheduleAppService.UploadAsync` 中读取员工账号 |
| `SirloinSession` | `SirloinSessionCacheItem` | `SessionDto` | `SessionAppService.GetAsync` |
| `Arrangement` | `ArrangementCacheItem` | `ArrangementDto` 及其嵌套 DTO | `ArrangementAppService.GetAsync` |

必需对象使用 `GetAsync` 的未找到语义，可空关联账户保留 `FindAsync` 的 `null` 语义。管理端用户详情由 Mapperly 映射基础用户资料，应用服务再补充关联账户和通过原会话查询得到的 `lastLoginTime`。管理端用户列表、排班列表、同步时按用户加载待更新的配置、按邮箱发码和频率统计等条件查询沿用原实现。

### 工作单元边界

应用层在调用 Entity Cache 前检查当前 ABP 工作单元的 `Options.IsTransactional`。非事务的只读查询使用 Entity Cache。事务工作单元内的按 ID 读取通过当前事务的仓储加载并映射，以读取本事务刚保存的数据，且不访问共享缓存。该规则也适用于排班 Reload 和排班上传中的用户资料查询，按各自的现有工作单元配置选择读取来源。

`SaveChangesAsync` 只保存数据库变更。ABP 在完成工作单元时派发已排队的变更事件，并在提交后再次执行缓存删除。另一方面，`EntityCacheBase.GetAsync` 和 `FindAsync` 的读缺失回填使用 `GetOrAddAsync`，默认即时写入共享缓存。隔离宿主的对照测试确认，事务内单独保存或随后通过仓储读取时，冷缓存保持为空。事务内使用 Entity Cache 时，冷缓存会回填未提交值，热缓存会返回事务开始前的值。通过仓储读取事务内的数据可以同时解决两种情况。[ABP 工作单元保存与完成](https://raw.githubusercontent.com/abpframework/abp/ecc3c95dba1d2061c81d35121e17c3db1ef696cd/framework/src/Volo.Abp.Uow/Volo/Abp/Uow/UnitOfWork.cs#L94-L162) · [ABP Entity Cache 回填实现](https://raw.githubusercontent.com/abpframework/abp/ecc3c95dba1d2061c81d35121e17c3db1ef696cd/framework/src/Volo.Abp.Ddd.Domain/Volo/Abp/Domain/Entities/Caching/EntityCacheBase.cs#L31-L69)

### 归属与认证

排班缓存键按聚合根 ID 共享。缓存未命中时，仓储仍执行 `IIsSirloinUserResource` 过滤。在返回排班详情前，根据过滤器状态检查缓存项的 `SirloinUserId` 是否匹配当前用户，沿用仓储的 404。即使某条排班已由其所有者填充缓存，其他用户也无法读取。保留会话角色与状态的现有 DTO 映射，缓存项仅含公开查询字段，验证码、密码摘要、JWT 和原始扩展属性不进入缓存。

账户启停、排班修改和删除、验证码验证都由现有仓储加载领域对象并在工作单元里持久化。`SessionAppService.VerifyAsync` 按 ID 读取的账户用于判断是否可以签发新 JWT，保留仓储读取。原有管理员和普通用户授权与旧 JWT 的有效期规则沿用现有实现。

### 失效与故障回退

聚合根的创建、变更和删除沿用 ABP Entity Cache 对 `EntityChangedEventData<TEntity>` 的处理。排班详情包括子项，EF Core 写入跟踪中的子项时可能没有排班根变更事件。为基本班次、班次映射和休假项的实体变更补充定向失效，按事件中的 `ArrangementId` 移除同一个排班缓存键，并接入工作单元提交后的失效处理。回归验证覆盖应用更新、同步和删除路径以及只改单个子项的情况。员工名单变化随排班根变更处理。

复用 ABP 分布式缓存对后端读写失败的回退行为。工作单元中待更新的聚合由写入路径通过仓储处理，未提交状态不写入共享缓存。测试继续使用 SQLite 和宿主的分布式内存缓存替身，在独立工作单元中验证缓存命中及失效，并模拟缓存访问异常。

## Risks / Trade-offs

- 分布式缓存发生故障时，资料读取可回源数据库。失效请求失败或与并发回填交错时，旧查询结果可能留到绝对过期。权限判断、验证码校验和新令牌签发使用原有的数据来源及校验规则。
- CacheItem 与 API DTO 独立演进，两段映射负责保留字段语义。排班映射需验证班次 ID 引用、列表和中文员工名在缓存序列化往返后仍与现有响应一致。

[ABP 10.7 Entity Cache 文档](https://abp.io/docs/10.7/framework/infrastructure/entity-cache) · [ABP 10.7.1 缓存失效实现](https://raw.githubusercontent.com/abpframework/abp/10.7.1/framework/src/Volo.Abp.Ddd.Domain/Volo/Abp/Domain/Entities/Caching/EntityCacheBase.cs)
