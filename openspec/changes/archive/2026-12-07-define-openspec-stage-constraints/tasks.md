# OpenSpec 阶段约束实施任务

## 1. 更新并验证配置

- [x] 1.1 将已确认的 YAML 写入 `openspec/config.yaml`。分别运行 `openspec instructions <阶段> --change define-openspec-stage-constraints --json`，确认 `proposal`、`design`、`specs` 与 `tasks` 输出各自的 `rules`，`apply` 输出含人工确认、后端编码规范和注释要求的 `context`。
- [x] 1.2 在人工确认修订后的提案与设计后，将归档约束加入 `openspec/config.yaml` 的 `context`，验证 `openspec instructions apply` 与 `openspec instructions archive` 都输出实施后等待人工评审和主动归档请求的要求。
