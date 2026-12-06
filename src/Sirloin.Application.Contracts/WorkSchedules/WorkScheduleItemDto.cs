using System;
using System.ComponentModel.DataAnnotations;

namespace Sirloin;

/// <summary>
/// 一个工作日的基本班次和加班时长。休假日直接在日数组对应位置使用 null。
/// </summary>
[Serializable]
public class WorkScheduleItemDto
{
    /// <summary>
    /// 中智基本班次 ID，使用门店配置 baseItems 中的 externalId 字符串。班次变更导致 ID 失效时，先重新同步门店配置。
    /// </summary>
    public required string BaseItemId { get; set; }
    
    /// <summary>
    /// 早加班小时数，比基本班次上班时间提前。可为 null，无加班时使用 null。传值范围为 0.5 至 7.5。
    /// </summary>
    [Range(0.5f, 7.5f)]
    public float? PreOt { get; set; }
    
    /// <summary>
    /// 晚加班小时数，比基本班次下班时间延后。可为 null，无加班时使用 null。传值范围为 0.5 至 7.5。
    /// </summary>
    [Range(0.5f, 7.5f)]
    public float? PostOt { get; set; }
}