using System;
using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Arrangements;

/// <summary>
/// 从Excel排班表的自定义班次映射到系统基本班次
/// </summary>
public class MapItem : Entity<Guid>
{
    public Guid ArrangementId { get; init; }
    
    /// <summary>
    /// 描述一个排班表中的一个自定义项
    /// </summary>
    [StringLength(SirloinArrangementConst.MaxUserDefinedItemNameLength)]
    public required string Name { get; init; }

    /// <summary>
    /// 映射到哪个基本班次
    /// </summary>
    public Guid BaseItemId { get; set; }
    
    /// <summary>
    /// 映射到哪个基本班次
    /// </summary>
    public required BaseItem BaseItem { get; set; }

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
    
    public MapItem(Guid id) : base(id){}
    
    [UsedImplicitly]
    private MapItem(){}
}