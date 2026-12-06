namespace Sirloin.Sessions;

public interface ISirloinSessionRepository : IBasicRepository<SirloinSession, Guid>
{
    Task<int> CountRecentVerifyingSessionAsync(Guid relativeAccountId, DateTime earlyAt, CancellationToken cancellation = default);

    /// <summary>
    /// 获取关联账户最近一次普通用户验证成功的时间。
    /// </summary>
    Task<DateTime?> FindLastSuccessfulUserLoginAsync(Guid accountId, CancellationToken cancellationToken = default);
}
