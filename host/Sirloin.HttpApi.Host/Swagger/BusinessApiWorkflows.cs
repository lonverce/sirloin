namespace Sirloin.Swagger;

internal static class BusinessApiWorkflows
{
    public const string Admin = """
        ## 管理端对接

        1. 匿名调用 `POST /admin-api/sessions`，仅提交配置的管理员邮箱 `emailAddress`。保存响应的会话 `id`，等待邮箱收码。
        2. 匿名调用 `POST /admin-api/sessions/{id}/verification`，提交字符串 `verifyCode`。先判断响应的字符串 `success`，值为 `"true"` 才从 `token` 取得 Admin JWT。值为 `"false"` 时读取剩余次数和验证码到期时间。
        3. 请求管理接口时发送 `Authorization: Bearer <JWT>`，可通过 `GET /admin-api/my/session` 查看当前令牌关联的会话。
        4. 用 `POST /admin-api/users` 给普通用户开户。返回的 `id` 是用户 ID，`sirloinAccountId` 是登录账户 ID。
        5. 用 `GET /admin-api/users` 分页查看用户及账户状态。用用户 `id` 请求 `GET /admin-api/users/{id}`，查看最近成功登录时间 `lastLoginTime`。
        6. 账户存在时，取用户资料中的 `sirloinAccountId` 作为路径参数 `{id}`，请求 `POST /admin-api/accounts/{id}/disable` 停用账户，或请求 `POST /admin-api/accounts/{id}/enable` 启用账户。根据响应的 `disabled` 更新页面状态。`account` 为 `null` 时，禁用账户启停操作。停用会阻止后续登录，已签发的 JWT 按原有效期验证。

        业务异常有时返回 `error.code` 和 `error.message`，字段验证错误还可能包含 `error.validationErrors`。JWT 的 401 或角色不足的 403 可能没有响应体。
        """;

    public const string User = """
        ## 用户端对接

        1. 匿名调用 `POST /user-api/sessions` 提交已开户且启用的邮箱。使用响应中的会话 `id` 调用 `POST /user-api/sessions/{id}/verification`，请求体传字符串 `verifyCode`。
        2. 验证结果的 `success` 是字符串。值为 `"true"` 时保存 `token` 并在后续请求发送 `Authorization: Bearer <JWT>`。值为 `"false"` 时读取 `allowRetryCount` 和 `expiresAt`。验证码过期或用尽次数后重新申请。普通用户的发码限额默认为每分钟 1 次、每小时 20 次、每 24 小时 50 次，受服务器配置影响。
        3. 首次配置或上游数据变化时调用 `POST /user-api/arrangements/reload`，再查询列表与门店详情。引用基本班次的站内 `id` 更新自定义班次映射，使用 `$type` 区分操作。
        4. 调用 `POST /user-api/schedules` 上传月排班。门店、品牌和员工标识取自门店详情，排班的 `baseItemId` 使用基本班次的中智 `externalId`。日数组与当月天数对齐，休假保留 `null`。上游班次变化时先同步配置，写入失败后核对上游数据再决定是否重试。

        业务异常有时返回 `error.code` 和 `error.message`，字段验证错误还可能包含 `error.validationErrors`。JWT 的 401 或角色不足的 403 可能没有响应体。
        """;
}
