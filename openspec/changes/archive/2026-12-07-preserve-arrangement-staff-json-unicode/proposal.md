# 保留排班员工 JSON 中的中文

## Why

`Arrangement.SetStaffs()` 生成的员工 JSON 已保留中文，但 ABP 保存整个 `ExtraProperties` 时会再次序列化。默认编码器将姓名写成 `\uXXXX`，给直接查看数据库中的排班数据带来不便。

## What Changes

- 调整排班实体持久化时外层 JSON 的编码，让新写入的 `SirloinArrangements.ExtraProperties` 直接保留员工姓名中的中文。
- 保留 `Staffs` 的 JSON 字符串格式，既有 Unicode 转义数据继续可读。存量列值随该列后续写入采用新格式。
- 用 SQLite 持久化测试检查列原文和旧记录回读。

## Capabilities

### New Capabilities

- `arrangement-persistence` — 规定排班员工数据在扩展属性中的 JSON 存储及读取兼容性。

### Modified Capabilities

## Impact

- 影响 `Arrangement` 整个 `ExtraProperties` 的写入编码，员工数据的领域接口与 API 契约沿用现有实现。
- 采用现有列和映射。无需数据库迁移或批量回填。
