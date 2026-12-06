using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Sirloin.Sessions;
using Volo.Abp.Validation;

namespace Sirloin.Endpoints;

internal static class UserEndpoints
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    internal static void Map(RouteGroupBuilder adminApi)
    {
        var users = adminApi.MapGroup("/users").WithTags("User")
            .RequireAuthorization(new AuthorizeAttribute
            {
                Roles = SirloinSessionConst.AdminRole,
                AuthenticationSchemes = "LocalAdmin,Bearer"
            });

        users.MapGet("", GetListAsync);
        users.MapPost("", CreateAsync);
        users.MapGet("/{id}", GetAsync);
    }

    /// <summary>
    /// 分页查询普通用户及其登录账户。
    /// </summary>
    /// <remarks>
    /// 前端使用 Admin 角色的 Bearer JWT。按用户创建时间降序排列，同一创建时间按用户 ID 降序排列。
    /// 列表包含账户已停用的用户。使用列表项的 id 查询用户详情，使用 sirloinAccountId 调用现有账户停用或启用接口。
    /// 关联账户缺失时 account 为 null，前端应禁用账户启停操作。
    /// </remarks>
    /// <param name="skipCount">需要跳过的用户数，非负整数，默认 0。</param>
    /// <param name="maxResultCount">本页最多返回的用户数，范围 1 至 100，默认 20。</param>
    /// <param name="appService">用户应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回本页用户与分页前的总数。当前页没有数据时，items 为空数组。</response>
    /// <response code="400">分页参数格式无效或超出范围。</response>
    /// <response code="401">缺少有效认证。</response>
    /// <response code="403">当前身份不具备管理员权限。</response>
    private static Task<AdminUserListResultDto> GetListAsync(
        [FromServices] IUserAppService appService,
        [FromQuery, Range(0, int.MaxValue)] int skipCount = 0,
        [FromQuery, Range(1, MaxPageSize)] int maxResultCount = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        // Minimal API 直接绑定查询参数，分页范围在调用应用服务前校验。
        var errors = new List<ValidationResult>();
        AddRangeError(skipCount, nameof(skipCount), 0, int.MaxValue, errors);
        AddRangeError(maxResultCount, nameof(maxResultCount), 1, MaxPageSize, errors);
        if (errors.Count > 0)
        {
            throw new AbpValidationException(errors);
        }

        return appService.GetAdminListAsync(skipCount, maxResultCount, cancellationToken);
    }

    /// <summary>
    /// 创建普通用户及其登录账户。
    /// </summary>
    /// <remarks>
    /// 前端使用 Admin 角色的 Bearer JWT。成功时同时创建并启用账户、绑定中智员工账号。账户名、邮箱、显示昵称和中智员工账号分别要求唯一，冲突时分别返回 SE:AccountNameInUsed、SE:EmailAddressInUsed、SE:UserDisplayNameInUsed 或 SE:UserStaffAccountInUsed。新用户随后使用开户邮箱走用户端验证码登录。
    /// </remarks>
    /// <param name="request">填写账户名、登录邮箱、展示昵称和 9 位中智员工账号。</param>
    /// <param name="appService">用户应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回创建的用户资料和关联的站内账户 ID。</response>
    /// <response code="400">字段格式不符合限制。</response>
    /// <response code="401">缺少有效认证。</response>
    /// <response code="403">管理员权限不足，或账户名、邮箱、昵称或员工账号已被使用。</response>
    private static async Task<UserDto> CreateAsync(
        [FromServices] IUserAppService appService,
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        return await appService.CreateAsync(request, cancellationToken);
    }

    /// <summary>
    /// 查询指定普通用户的资料及最近成功登录时间。
    /// </summary>
    /// <remarks>
    /// 前端使用 Admin 角色的 Bearer JWT。响应保留基础用户资料并提供关联登录账户及 lastLoginTime。从未成功登录时 lastLoginTime 为 null。
    /// 账户存在时，使用 sirloinAccountId 调用现有账户停用或启用接口。关联账户缺失时 account 为 null，前端应禁用账户启停操作。
    /// </remarks>
    /// <param name="id">站内用户 GUID，取列表项或创建用户返回的 id。</param>
    /// <param name="appService">用户应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回指定用户的资料、关联账户及最近成功登录时间。</response>
    /// <response code="401">缺少有效认证。</response>
    /// <response code="403">当前身份不具备管理员权限。</response>
    /// <response code="404">用户不存在。</response>
    private static Task<AdminUserDetailDto> GetAsync(
        [FromServices] IUserAppService appService,
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        return appService.GetAdminDetailAsync(id, cancellationToken);
    }

    private static void AddRangeError(int value, string name, int min, int max, List<ValidationResult> errors)
    {
        if (value < min || value > max)
        {
            var range = new RangeAttribute(min, max);
            errors.Add(new ValidationResult(range.FormatErrorMessage(name), [name]));
        }
    }
}
