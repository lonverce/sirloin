using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 管理端列表及详情共用的用户和账户资料。用户字段沿用普通用户资料契约。
/// </summary>
public abstract class AdminUserSummaryDto : EntityDto<Guid>
{
    /// <summary>
    /// 关联站内登录账户的 GUID，用作账户查询、停用和启用接口的路径参数 id。
    /// </summary>
    public Guid SirloinAccountId { get; set; }

    /// <summary>
    /// 用户在 Sirloin 内的展示昵称。
    /// </summary>
    public required string DisplayName { get; set; }

    /// <summary>
    /// 用户绑定的中智员工账号，用于同步门店和上传排班。
    /// </summary>
    public required string StaffAccount { get; set; }

    /// <summary>
    /// 登录账户及其启停状态。历史用户缺少关联账户时为 null，此时无法操作登录状态。
    /// </summary>
    public AccountDto? Account { get; set; }
}
