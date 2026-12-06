# OpenSpec 阶段约束设计

## Context

项目配置采用 `spec-driven`。本机 OpenSpec CLI 会把 `context` 加载到 Create、Apply 和 Archive 指令，并从 `rules` 加载 `proposal`、`design`、`specs` 与 `tasks` 各自的规则。

## Goals / Non-Goals

通过项目配置提供各阶段可直接使用的约束。后端规范以仓库既有 C#/.NET/ABP 代码及同模块惯例为依据，交付物集中于 OpenSpec 项目配置。

## Decisions

将下面的内容写入 `openspec/config.yaml`。实施前确认、后端编码和人工发起归档的要求放在 Apply 与 Archive 可读取的 `context` 中。各规划阶段的范围约束放在对应的 `rules` 中。

```yaml
schema: spec-driven

context: |
  所有变更遵循仓库标准 OpenSpec 流程。实施前必须取得对当前提案和设计的明确人工确认。提案或设计有实质变化时须重新确认。
  实施和验证完成后提交结果供人工评审，变更保留在活动目录。人工完成评审并主动明确要求归档该变更后，才执行归档阶段的主规格同步和归档。
  后端实施遵循仓库既有 C#、.NET、ABP 的分层、命名和格式约定，优先复用现有实现，使用清晰的命名与易读的控制流。
  为新增或修改的对外契约补充 XML 文档，按需说明输入、输出、异常和副作用。为关键业务规则及非显而易见的分支、边界条件、兼容处理补充详细注释，解释原因、约束和影响，并随代码变更同步维护。

rules:
  proposal:
    - 以满足用户目标和验收条件的最小 MVP 为范围，明确本次交付边界，将可独立交付的功能或重构留作后续变更。
  design:
    - 采用满足已确认目标的最小可行方案，优先复用现有接口、数据模型和组件。范围发生实质变化时更新提案并重新提交人工确认。
  specs:
    - 规格仅覆盖已确认范围内可观察、可验证的行为与必要兼容性。
  tasks:
    - 任务对应已确认的提案、设计及规格，每项任务注明可验证的完成条件。
    - 涉及后端代码的任务将编码约定、关键逻辑的注释和可读性纳入验收。
```

## Risks / Trade-offs

这些规则由 OpenSpec 随指令提供，人工确认与代码审查负责判断是否符合要求。用 `openspec instructions` 逐个检查四类规划材料的 `rules` 及 Apply 与 Archive 的 `context`。
