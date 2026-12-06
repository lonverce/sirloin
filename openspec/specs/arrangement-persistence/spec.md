# arrangement-persistence Specification

## Purpose

规定排班员工名单的数据库存储格式，使维护人员可以直接查看员工姓名中的中文，同时确保应用能够读取既有格式的排班记录。

## Requirements

### Requirement: Preserve Chinese names in written arrangement JSON

应用 MUST 在写入 `SirloinArrangements.ExtraProperties` 时保留员工姓名中的中文字符。`Staffs` 的值 SHALL 继续是可解析为员工列表的 JSON 字符串。

#### Scenario: Write a staff name containing Chinese

- **WHEN** 应用保存员工姓名为“测试员工”的排班
- **THEN** 数据库列原文包含“测试员工”，从中提取 `Staffs` 并解析后可取得原来的员工编号和姓名

#### Scenario: Write a staff name containing JSON special characters

- **WHEN** 应用保存包含中文、双引号和反斜杠的员工姓名
- **THEN** 数据库列原文保留姓名中的中文，解析两层 JSON 后得到完整的原始姓名

### Requirement: Read previously stored arrangement JSON

应用 MUST 能继续读取现有排班中以 Unicode 转义保存的员工编号和姓名。

#### Scenario: Read an existing escaped staff name

- **GIVEN** 数据库中已有使用 Unicode 转义表示“测试员工”的排班记录
- **WHEN** 应用读取排班的员工列表
- **THEN** 员工编号和姓名与原始数据一致
