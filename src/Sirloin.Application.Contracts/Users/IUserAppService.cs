using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Sirloin;

public interface IUserAppService : IApplicationService
{
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    
    Task<UserDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询站内普通用户及其登录账户。
    /// </summary>
    Task<AdminUserListResultDto> GetAdminListAsync(int skipCount, int maxResultCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询指定用户的账户资料和最近成功登录时间。
    /// </summary>
    Task<AdminUserDetailDto> GetAdminDetailAsync(Guid userId, CancellationToken cancellationToken = default);
}
