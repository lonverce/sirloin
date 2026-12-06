# openspec-change-workflow Specification

## Purpose

规定仓库如何限定变更范围、确认实施依据、检查后端代码可读性并等待人工发起归档，使参与者在 OpenSpec 各阶段都能看到对应要求。

## Requirements

### Requirement: Bound planning to the minimum viable change

OpenSpec 提案与设计 MUST 围绕已确认的目标，采用满足验收条件的最小 MVP。规格与任务 MUST 对应已确认范围。

#### Scenario: Plan a change with optional enhancements

- **WHEN** 提案发现能独立交付的可选功能、重构或配置调整
- **THEN** 本次设计、规格和任务只纳入完成已确认目标所必需的工作

### Requirement: Require human approval and readable backend code

OpenSpec 实施指令 MUST 提示人工确认提案与设计的前置要求。后端实施 MUST 遵循仓库既有分层和编码约定，并通过清晰命名和关键逻辑的详细注释保证可读性。

#### Scenario: Start implementation after review

- **WHEN** 实施者获取 OpenSpec Apply 指令
- **THEN** 指令包含人工确认要求及后端编码和注释约束

#### Scenario: Change backend code with non-obvious behavior

- **WHEN** 后端改动引入业务约束、异常处理或兼容性逻辑
- **THEN** 代码按同模块约定组织，并在相关位置详细说明原因、边界条件和涉及的副作用

### Requirement: Wait for a human-initiated archive request

OpenSpec 实施和归档指令 MUST 提示人工归档要求。实施和验证完成后，变更 MUST 保留在活动目录等待人工评审。归档阶段的规格同步和目录移动 MUST 等到人工完成评审并主动要求归档该变更后再执行。

#### Scenario: Implementation tasks are complete

- **WHEN** 实施和验证完成，人工尚未提出归档请求
- **THEN** 提交实施结果供评审，变更及其规格增量保留在活动目录

#### Scenario: A human requests archive after review

- **WHEN** 人工评审后明确要求归档指定变更
- **THEN** 按 OpenSpec 流程检查该变更、同步主规格并移动到归档目录
