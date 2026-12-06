# 为领域聚合根引入分布式 Entity Cache

## Why

账户详情、用户资料、会话详情和门店排班详情的按 ID 读取目前都会查询数据库。通过现有 Redis/Tair 上的 ABP Entity Cache，重复读取可以复用缓存，同时保持各业务接口的查询结果和访问范围。

## What Changes

- 为 `SirloinAccount`、`SirloinUser`、`SirloinSession` 和 `Arrangement` 注册按主键读取的 ABP Entity Cache。
- 将应用层非事务工作单元中的只读主键查询接入 Entity Cache。事务工作单元中的按 ID 读取走当前事务的仓储，保留事务内先写后读的语义。管理端用户详情中的最近成功登录时间仍按会话查询，分页、列表和其他条件查询沿用现有仓储。
- 更新、删除和邮箱验证码验证继续从仓储读取领域对象。用于决定是否签发新 JWT 的账户状态仍以数据库为准。
- 为四个聚合根及排班嵌套数据定义独立的缓存结构。通过 Mapperly 将领域实体映射为 CacheItem，应用服务读取后再映射为现有 API DTO。
- 保留排班详情的用户归属限制，并覆盖聚合根及排班子项提交变更后的缓存失效。缓存只包含查询所需的字段。

## Capabilities

### New Capabilities

- `aggregate-entity-cache` — 定义领域聚合根按 ID 读取的缓存行为、数据隔离、失效和数据库回退。

### Modified Capabilities

无。

## Impact

- 涉及应用模块、按 ID 读取的应用服务及相关测试。排班子项变更由针对该聚合的失效机制覆盖。
- 复用现有 ABP 版本、Redis/Tair 配置、API 契约及数据库结构。
