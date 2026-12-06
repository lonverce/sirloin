# 排班员工 JSON 编码实施任务

## 1. 配置排班持久化编码

- [x] 1.1 在 `SirloinEntityFrameworkCoreModule` 中一次性设置 `ExtraPropertiesValueConverter<Arrangement>` 的写入编码器，保留 `SetStaffs()` 的内层配置。扩展 `PersistenceTests`，用 SQLite 原始 SQL 读取列原文，确认中文直接可见，并验证包含双引号和反斜杠的姓名可完整往返。
- [x] 1.2 在 SQLite 中写入使用旧编码的 `ExtraProperties` 测试列值，再通过正常的 EF Core 实体加载和 `GetStaffs()` 断言员工编号和姓名正确。

## 2. 回归验证

- [x] 2.1 运行 `dotnet test test/Sirloin.EntityFrameworkCore.Tests/Sirloin.EntityFrameworkCore.Tests.csproj`，通过新增持久化断言和其余测试，并用 `git diff` 确认迁移及模型快照无变更。
