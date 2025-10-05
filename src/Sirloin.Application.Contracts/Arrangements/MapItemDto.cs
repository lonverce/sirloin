using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin.Arrangements;

[Serializable]
public class MapItemDto : EntityDto<Guid>
{
    public required string Name { get; set; }

    /// <summary>
    /// 映射到哪个基本班次
    /// </summary>
    public Guid BaseItemId { get; set; }

    /// <summary>
    /// 比正常上班时间提前多少个小时
    /// </summary>
    public float? PreOt { get; set; }

    /// <summary>
    /// 比正常下班时间推迟多少各小时
    /// </summary>
    public float? PostOt { get; set; }
    
    public bool SupportAutoAdd { get; set; }
    
    public bool IsAutoAddByPost { get; set; }
}