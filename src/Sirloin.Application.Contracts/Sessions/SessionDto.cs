using System;
using Sirloin.Sessions;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 登录会话详情。继承的 id 是站内会话 GUID，与申请验证码时返回的会话 ID 对应。
/// </summary>
[Serializable]
public class SessionDto : EntityDto<Guid>
{
    /// <summary>
    /// 会话角色字符串，Admin 表示管理员，User 表示普通用户。调用受保护接口时必须使用角色匹配的令牌。
    /// </summary>
    public required string Role { get; set; }
    
    /// <summary>
    /// 此会话关联的站内登录账户 GUID。
    /// </summary>
    public Guid SirloinAccountId { get; set; }
    
    /// <summary>
    /// 登录方式的数值。0 为未知，1 为邮箱验证码，2 为密码方式枚举值。当前邮箱入口创建值为 1 的会话。
    /// </summary>
    public SirloinSessionCreateType CreateType { get; set; }
    
    /// <summary>
    /// 会话状态的数值。0 为无效，1 为待验证，2 为已拒绝，3 为已验证。
    /// </summary>
    public SirloinSessionStatus Status { get; set; }
    
    /// <summary>
    /// 服务端创建验证码会话时的时间，使用 JSON 日期时间格式。
    /// </summary>
    public DateTime CreationTime { get; set; }
    
    /// <summary>
    /// 会话到期时间。待验证时是验证码截止时间，验证成功后是会话和签发的 JWT 的到期时间。
    /// </summary>
    public DateTime ExpirationTime { get; set; }
}