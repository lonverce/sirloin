# Swagger 注释与业务流程设计

## Context

当前 Swashbuckle 配置生成两份业务文档，保留既有分组、Bearer 安全定义和多态判别字段。控制器和契约程序集目前未输出供 Swagger 读取的 XML 文档。测试宿主已经可以在隔离外部服务的情况下生成并校验两份 JSON。

## Goals / Non-Goals

以前端实际使用的两份生成 JSON 为交付和验收入口。源码注释与接口实现共同维护。沿用现有运行时路由、授权与序列化行为，业务文档继续按原有前缀分组。

## Decisions

### 生成与注释

- 为 `Sirloin.HttpApi` 和 `Sirloin.Application.Contracts` 启用 XML 文档生成。在宿主现有的 `SetupSwagger` 中按程序集名称从应用输出目录载入 XML。通过生成后的 JSON 验证引用项目的 XML 在构建和发布输出中可用。 [Swashbuckle XML 注释文档](https://swashbuckleaspnetcore.readthedocs.io/en/latest/cookbook/including-xml-comments.html)
- 控制器动作使用 `summary`、`remarks` 和 `param`，分别写任务、调用上下文和客户端传参。按实际行为记录响应及业务错误。DTO 类型与公开字段使用 XML 注释说明用途、必填或空值、单位、ID 来源和相关行为。认证中间件参数、服务注入和取消令牌等内部参数沿用生成器现有公开边界。
- 验证嵌套引用、`allOf` 继承和 `oneOf` 分支在生成后都能找到说明。对于当前 API 引用的框架继承字段或错误模型，XML 无法补齐时使用小范围 Swagger Schema Filter 补充，例如实体 `id` 和公共业务错误对象。采用模型内的字段说明标注现有会话状态的数值含义。
- 对已声明 `AllowAnonymous` 的操作输出 `security: []`，覆盖文档的全局 Bearer 要求。对受保护操作说明所需角色，对共用的 `my/session` 说明它读取当前令牌的会话。保留现有 `LocalAdmin` 认证逻辑，前端流程描述采用 Bearer JWT。 [OpenAPI Operation 安全定义](https://spec.openapis.org/oas/v3.0.4.html#operation-object)

### 业务内容

| 范围 | 生成 JSON 中需要说明的内容 |
| --- | --- |
| 管理端和用户端会话 | 各自申请验证码，再用返回的 `id` 调用验证码验证路径。说明账号来源、实际发送限制、过期与失败处理。区分字符串判别值 `success: "true"` 和 `success: "false"`，以及验证码有效期与 JWT 有效期。 |
| 管理员开户和账号启停 | 创建用户同时创建并启用关联账号。区分用户 ID 和账户 ID，说明邮箱及用户名等唯一性校验、中智员工账号格式、账号启停的实际作用。 |
| 排班配置 | 先同步配置，再列表和详情，按需更新映射。说明 `reload` 对门店、员工、基本班次和已不在同步范围内门店的影响。更新请求按 `mapItems` 和 `offItems` 各自的 `$type` 应用增量操作，说明每个分支传什么、同名限制，以及自动加班对名称和加班字段的影响。 |
| 排班上传 | 使用当前用户绑定的中智员工账号提交。说明门店和品牌来自排班详情，员工 ID 来自门店员工名单，上传 `baseItemId` 对应基本班次的 `externalId`，映射规则引用的是站内基本班次 `id`。说明可上传月份以服务端明日所在月份及其后一个月为准，员工数组的唯一性、每天占一个元素、`null` 表示休假以及加班小时范围。上传会写入上游，遇到部分提交或超时应依据实际结果处理。 |

在两份文档的 `info.description` 中说明各自的主流程和对应路由，操作说明中放局部规则。验证码验证、映射增量和月排班提交提供使用虚拟数据的 JSON 示例。完整月排班示例的日数组长度必须与示例年月相符。

## Risks / Trade-offs

- 标签或类型说明可能在生成时因引用折叠丢失。测试读取最终 JSON，按操作和引用后的字段逐项校验，报告缺失项的路径和字段名。
- 文档会区分运行时校验、上游约束和业务预期。示例按现有 JSON 字段与行为核对，避免把建议误写成已实现的后端限制。
