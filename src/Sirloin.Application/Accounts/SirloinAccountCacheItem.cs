namespace Sirloin.Accounts;

/// <summary>
/// 账户详情的缓存快照，只存储对外查询所需的账户资料和启停状态。
/// </summary>
public sealed class SirloinAccountCacheItem
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string EmailAddress { get; set; }
    public bool Disabled { get; set; }
}
