using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Sessions;

namespace Sirloin.Controllers;

[Authorize(Roles = SirloinSessionConst.AdminRole, AuthenticationSchemes = "LocalAdmin,Bearer")]
[Route("admin-api/users")]
public class UserController(IUserAppService appService) : SirloinController
{
    /// <summary>
    /// 创建普通用户及其登录账户。
    /// </summary>
    /// <remarks>
    /// 前端使用 Admin 角色的 Bearer JWT。成功时同时创建并启用账户、绑定中智员工账号。账户名、邮箱、显示昵称和中智员工账号分别要求唯一，冲突时分别返回 SE:AccountNameInUsed、SE:EmailAddressInUsed、SE:UserDisplayNameInUsed 或 SE:UserStaffAccountInUsed。新用户随后使用开户邮箱走用户端验证码登录。
    /// </remarks>
    /// <param name="request">填写账户名、登录邮箱、展示昵称和 9 位中智员工账号。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回创建的用户资料和关联的站内账户 ID。</response>
    /// <response code="400">字段格式不符合限制。</response>
    /// <response code="401">缺少有效认证。</response>
    /// <response code="403">管理员权限不足，或账户名、邮箱、昵称或员工账号已被使用。</response>
    [HttpPost]
    public async Task<UserDto> CreateAsync([FromBody]CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        return await appService.CreateAsync(request, cancellationToken);
    }

    /// <summary>
    /// 查询指定普通用户的资料。
    /// </summary>
    /// <remarks>
    /// 前端使用 Admin 角色的 Bearer JWT。通过站内用户 ID 查看绑定的中智员工账号及关联登录账户 ID。
    /// </remarks>
    /// <param name="id">站内用户 GUID，取创建用户返回的 id。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回指定用户的资料。</response>
    /// <response code="401">缺少有效认证。</response>
    /// <response code="403">当前身份不具备管理员权限。</response>
    /// <response code="404">用户不存在。</response>
    [HttpGet("{id}")]
    public async Task<UserDto> GetAsync([FromRoute]Guid id, CancellationToken cancellationToken = default)
    {
        return await appService.GetAsync(id, cancellationToken);
    }
}
