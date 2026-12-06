# aggregate-entity-cache Specification

## Purpose

通过现有分布式缓存复用账户、用户、会话与排班配置的按 ID 查询结果，降低重复数据库读取，同时保留排班配置的访问范围、登录校验和已提交数据的读取语义。

## Requirements

### Requirement: Cache read-only aggregate lookups by ID

应用层以主键读取账户、用户、会话或排班配置的资料时，非事务的只读查询 MUST 使用分布式 Entity Cache。缓存未命中时 SHALL 使用现有仓储加载所需数据。查询结果、必需对象缺失时的错误和可选关联账户缺失时的 `null` MUST 保持兼容。

#### Scenario: Read the same aggregate in independent requests

- **WHEN** 同一聚合根在缓存有效期内被授权连续读取，且期间无提交的变更
- **THEN** 首次调用从仓储读取，后续调用复用分布式缓存，返回相同字段和内容。排班详情包含基本班次、映射、休假项及员工名单

#### Scenario: Resolve missing data and cache service errors

- **WHEN** 主键对应的记录缺失，或分布式缓存读写报错而数据库仍可用
- **THEN** 查询按仓储结果返回数据、原有未找到错误或可选关联的 `null`。缓存故障不会改变查询结果的格式

### Requirement: Separate cached data from API response contracts

每种聚合根 MUST 使用与 API DTO 独立定义的 CacheItem。排班缓存中的嵌套集合 SHALL 同样使用独立的缓存结构。应用服务对外返回缓存数据时 MUST 经 Mapperly 映射至现有 API DTO。

#### Scenario: Map a deserialized cache item to the existing response

- **WHEN** 应用服务从分布式缓存读取并还原 CacheItem，再构造 API 响应
- **THEN** 四类聚合的响应与直接从仓储映射的结果一致，包括排班子项关联、员工名单及管理端用户详情的可空关联账户。缓存类型不会出现在 Swagger 契约中

### Requirement: Preserve arrangement ownership for cached reads

启用用户资源过滤时，排班详情 MUST 依据当前用户和配置所有者判断访问范围。缓存命中、未命中及回退到数据库时 SHALL 使用相同的归属规则。

#### Scenario: Request another user's arrangement before and after cache population

- **WHEN** 其他用户分别在缓存为空和所有者已填充缓存后请求同一排班配置
- **THEN** 两次请求均返回现有的未找到响应，且所有者仍能读取自己的完整配置

### Requirement: Invalidate cached aggregate data on committed changes

聚合根更新或删除提交后，在缓存服务正常且无并发写入时，下一次读取 MUST 反映数据库的新状态。排班的基本班次、班次映射、休假项和员工名单变化 SHALL 使该排班的缓存失效。回滚的数据 MUST 不出现在其他请求中。

#### Scenario: Read after a committed or rolled-back mutation

- **WHEN** 缓存已填充，随后账户状态、会话状态、排班配置或排班子项发生提交的变更，或者相关事务回滚
- **THEN** 提交后读取返回更新后的数据或原有未找到响应，回滚后读取返回已提交的数据

#### Scenario: Read inside the same transaction after saving a mutation

- **WHEN** 应用服务在事务工作单元内保存聚合根变更后，再通过按 ID 查询读取同一聚合根
- **THEN** 查询通过当前事务的仓储读到刚保存的数据，且不读写共享缓存。事务回滚后，独立请求读取已提交的数据。该规则适用于共享缓存已有条目或为空的情况

### Requirement: Keep authentication and writes on authoritative data

聚合根的修改 MUST 使用仓储加载的领域实体。验证码校验、会话状态流转以及新 JWT 签发前的账户状态判断 MUST 读取数据库。缓存内容 SHALL 仅包含现有查询所需的字段。

#### Scenario: Verify a login after an account was disabled

- **WHEN** 已启用账户的资料曾被缓存，随后账户被停用，普通用户提交此前申请的验证码
- **THEN** 账户状态判断以数据库为准并拒绝签发新令牌，已签发的 JWT 按原有效期验证，缓存中无验证码、密码摘要或 JWT
