using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 门店的中智基本班次。继承的 id 是 Sirloin 站内班次 GUID，用于配置班次映射。
/// </summary>
[Serializable]
public class BaseItemDto : EntityDto<Guid>
{
    /// <summary>
    /// 中智基本班次的显示名称，例如早班或晚班。
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// 中智返回的上班时间字符串，例如 09:00。
    /// </summary>
    public required string From { get; set; }

    /// <summary>
    /// 中智返回的下班时间字符串，例如 18:00。
    /// </summary>
    public required string To { get; set; }
    
    /// <summary>
    /// 中智班次是否标为共享。新建门店配置时，名称为两个字符的共享班次可生成同名初始映射。
    /// </summary>
    public bool IsShared { get; set; }

    /// <summary>
    /// 中智基本班次 ID。用于排班上传请求的 baseItemId。
    /// </summary>
    public required string ExternalId { get; set; }
}