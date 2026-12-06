using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 用户资料。普通用户的 id 是站内用户 GUID。管理员验证码登录返回用于展示的管理员资料。
/// </summary>
public class UserDto : EntityDto<Guid>
{
    /// <summary>
    /// 关联站内登录账户的 GUID。普通用户可用此值作为管理端账户接口的 id。
    /// </summary>
    public Guid SirloinAccountId { get; set; }
    
    /// <summary>
    /// 用户在 Sirloin 内的展示昵称。
    /// </summary>
    public required string DisplayName { get; set; }
    
    /// <summary>
    /// 用户绑定的中智员工账号，用于同步门店和上传排班。管理员会话中的该值为空字符串。
    /// </summary>
    public required string StaffAccount { get; set; }
}