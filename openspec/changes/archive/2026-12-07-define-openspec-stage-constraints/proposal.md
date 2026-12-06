# 明确 OpenSpec 各阶段约束

## Why

仓库已要求按 OpenSpec 流程推进改动，并在实施前人工确认提案和设计。需要将最小 MVP 和后端代码可读性的要求加入 OpenSpec 项目配置，让规划和实施时都能看到对应约束。

## What Changes

- 提案和设计以满足已确认目标的最小 MVP 为边界。规格和任务仅覆盖范围内可以验收的行为。
- 实施阶段遵循仓库现有的 C#、.NET、ABP 后端编码约定，使用清楚的命名并为关键逻辑补充详细注释。
- 在 OpenSpec 指令中明确实施前的提案与设计确认要求，以及实施和验证完成后等待人工评审与主动归档请求的要求。

## Capabilities

### New Capabilities

- `openspec-change-workflow` — 约束变更规划范围、实施前人工确认、后端代码可读性和人工发起归档。

### Modified Capabilities

## Impact

- 修改 `openspec/config.yaml`，沿用仓库现有的 `spec-driven` 工作流。
