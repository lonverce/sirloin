namespace Sirloin.Users;

/// <summary>
/// 用户资料的缓存快照。关联账户状态和最近登录时间由各自的查询提供。
/// </summary>
public sealed class SirloinUserCacheItem
{
    public Guid Id { get; set; }
    public Guid SirloinAccountId { get; set; }
    public required string DisplayName { get; set; }
    public required string StaffAccount { get; set; }
}
