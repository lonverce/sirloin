using System;

namespace Sirloin;

/// <summary>
/// 管理端用户详情，包含登录账户和最近成功登录时间。
/// </summary>
public class AdminUserDetailDto : AdminUserSummaryDto
{
    /// <summary>
    /// 最近一次普通用户会话通过验证码验证的时间。已过期的成功会话仍计入历史，从未成功登录时为 null。
    /// </summary>
    public DateTime? LastLoginTime { get; set; }
}
