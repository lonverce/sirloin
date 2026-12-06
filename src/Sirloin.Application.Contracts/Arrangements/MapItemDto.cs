using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 自定义班次代码到中智基本班次的站内映射。继承的 id 是映射 GUID，用于更新或删除这条映射。
/// </summary>
[Serializable]
public class MapItemDto : EntityDto<Guid>
{
    /// <summary>
    /// 前端排班表中的自定义班次代码。
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// 站内基本班次 GUID，关联本门店 baseItems 中的 id。提交月排班时使用关联班次的 externalId。
    /// </summary>
    public Guid BaseItemId { get; set; }

    /// <summary>
    /// 固定的早加班小时数，即比基本班次上班时间提前的小时数。null 表示没有固定值。
    /// </summary>
    public float? PreOt { get; set; }

    /// <summary>
    /// 固定的晚加班小时数，即比基本班次下班时间延后的小时数。null 表示没有固定值。
    /// </summary>
    public float? PostOt { get; set; }
    
    /// <summary>
    /// true 表示启用自动加班，后端保存映射时会将固定早晚加班都置为 null。
    /// </summary>
    public bool SupportAutoAdd { get; set; }
    
    /// <summary>
    /// 启用自动加班时，true 表示自动加班计在班后，false 表示计在班前。固定加班模式由两个小时数字段表达。
    /// </summary>
    public bool IsAutoAddByPost { get; set; }
}