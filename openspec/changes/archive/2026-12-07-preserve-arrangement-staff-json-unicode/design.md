# 排班员工 JSON 编码设计

## Context

`Arrangement.SetStaffs()` 先将员工列表编码为 JSON 字符串，`GetStaffs()` 依赖这个值类型。ABP 10.7.1 的 `ConfigureByConvention()` 为 `Arrangement.ExtraProperties` 注册 `ExtraPropertiesValueConverter<Arrangement>`。转换器使用自己的静态 `SerializeOptions` 将整个字典序列化为数据库列值。

## Goals / Non-Goals

- 写入时保留两层 JSON 的现有结构，读回时沿用 ABP 转换器与领域方法。
- 改动集中在排班实体的持久化编码。表结构和存量重写属于独立工作。

## Decisions

- 在 `SirloinEntityFrameworkCoreModule` 的静态构造函数中，将 `ExtraPropertiesValueConverter<Arrangement>.SerializeOptions.Encoder` 设置为 `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`。显式静态构造函数让设置在模块首次实例化前执行一次，避免同进程创建多个 ABP 宿主时重复修改已锁定的序列化选项。
- `SetStaffs()` 继续使用当前的显式编码器。若内层使用默认配置，姓名会先变成 `\uXXXX`。外层会把其中的反斜杠写为 `\\`，因为 `Staffs` 的值是普通字符串。将 `Staffs` 改存为 JSON 数组会改变列内结构，也需要为旧字符串增加兼容读取。

## Risks / Trade-offs

- 编码器作用于 `Arrangement` 的全部扩展属性值，作用域由转换器的实体类型参数限定。JSON 在存储时仍会按规范转义双引号、反斜杠和控制字符。持久化测试覆盖同一姓名同时包含中文、双引号和反斜杠的情况。
- 通过 SQLite 测试读取未经 JSON 解析的列原文，避免仅靠 `GetStaffs()` 的往返结果掩盖编码回归。

## Migration Plan

新记录及后续重写该列的记录使用新编码。早期记录按原有格式读取。回滚应用版本后，既有转换器可以读取包含中文原文的合法 JSON 字符串。
