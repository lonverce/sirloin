using System.Collections.Generic;

namespace Sirloin;

/// <summary>
/// 管理端用户的分页结果。
/// </summary>
public class AdminUserListResultDto
{
    /// <summary>
    /// 本页用户，按创建时间降序排列，同一创建时间按用户 ID 降序排列。没有本页数据时为空数组。
    /// </summary>
    public required List<AdminUserListItemDto> Items { get; set; }

    /// <summary>
    /// 应用分页前的普通用户总数，包含已禁用和缺少关联账户的用户。
    /// </summary>
    public long TotalCount { get; set; }
}
