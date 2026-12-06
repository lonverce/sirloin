using Sirloin.Accounts;

namespace Sirloin.Users;

public interface ISirloinUserRepository : IBasicRepository<SirloinUser, Guid>
{
    Task<SirloinUser?> FindByAccountAsync(Guid accountId, CancellationToken cancellationToken = default);
    
    Task<SirloinUser?> FindByDisplayNameAsync(string displayName, CancellationToken cancellationToken = default);
    
    Task<SirloinUser?> FindByStaffAccountAsync(string staffAccount, CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询指定页的用户及关联账户，账户缺失时仍返回该用户。
    /// </summary>
    Task<List<(SirloinUser User, SirloinAccount? Account)>> GetManagementPageAsync(int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default);
}
