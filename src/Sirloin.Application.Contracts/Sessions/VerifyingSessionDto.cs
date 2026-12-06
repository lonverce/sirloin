using System;
using Sirloin.Sessions;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 待验证的登录会话。将继承的 id 原样传给验证码验证路由。此时还没有令牌。
/// </summary>
[Serializable]
public class VerifyingSessionDto: EntityDto<Guid>
{
    /// <summary>
    /// 会话状态的数值。申请成功时为 1（等待验证码验证）。
    /// </summary>
    public SirloinSessionStatus Status { get; set; }
    
    /// <summary>
    /// 服务器创建此验证码会话的时间，使用 JSON 日期时间格式。
    /// </summary>
    public DateTime CreationTime { get; set; }
    
    /// <summary>
    /// 验证码截止时间。默认自申请起 10 分钟，以服务端返回值为准，过期后重新申请会话。
    /// </summary>
    public DateTime ExpirationTime { get; set; }
}
