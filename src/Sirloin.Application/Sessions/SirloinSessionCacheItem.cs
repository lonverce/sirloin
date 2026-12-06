namespace Sirloin.Sessions;

/// <summary>
/// 会话详情的缓存快照。角色单独从领域对象提取，避免缓存含验证码的扩展属性。
/// </summary>
public sealed class SirloinSessionCacheItem
{
    public Guid Id { get; set; }
    public required string Role { get; set; }
    public Guid SirloinAccountId { get; set; }
    public SirloinSessionCreateType CreateType { get; set; }
    public SirloinSessionStatus Status { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime ExpirationTime { get; set; }
}
