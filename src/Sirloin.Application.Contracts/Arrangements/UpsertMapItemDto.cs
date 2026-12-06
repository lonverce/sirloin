using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sirloin.Arrangements;

namespace Sirloin;

/// <summary>
/// 班次映射操作的基类，通过字符串 $type 区分 create、update 和 delete。删除操作只读取 id。
/// </summary>
[Serializable]
[JsonPolymorphic]
[JsonDerivedType(typeof(UpdateMapItemDto), "update")]
[JsonDerivedType(typeof(CreateMapItemDto), "create")]
[JsonDerivedType(typeof(DeleteMapItemDto), "delete")]
public class UpsertMapItemDto
{
    /// <summary>
    /// 创建或更新时指向本门店现有 baseItems 的站内 GUID。删除时不使用此字段。
    /// </summary>
    public Guid BaseItemId { get; set; }

    /// <summary>
    /// 固定早加班时长，单位为小时。null 表示不设置，启用自动加班时保存为 null。
    /// </summary>
    public float? PreOt { get; set; }

    /// <summary>
    /// 固定晚加班时长，单位为小时。null 表示不设置，启用自动加班时保存为 null。
    /// </summary>
    public float? PostOt { get; set; }
    
    /// <summary>
    /// 默认 false。true 时自定义代码不得含加号，固定早晚加班时长会被清除。删除时不使用。
    /// </summary>
    public bool SupportAutoAdd { get; set; }
    
    /// <summary>
    /// 默认 false。自动加班启用时，true 代表班后，false 代表班前。删除时不使用。
    /// </summary>
    public bool IsAutoAddByPost { get; set; }
}

/// <summary>
/// 更新既有班次映射。$type 传 update，可替换关联基本班次和加班设置，名称沿用既有值。
/// </summary>
[Serializable]
public class UpdateMapItemDto : UpsertMapItemDto
{
    /// <summary>
    /// 要更新的站内班次映射 GUID，取自配置详情的 mapItems 中对应记录的 id。
    /// </summary>
    public required Guid Id { get; set; }
}

/// <summary>
/// 创建新的班次映射。$type 传 create，提供名称和同一门店下的基本班次 ID。
/// </summary>
[Serializable]
public class CreateMapItemDto : UpsertMapItemDto
{
    /// <summary>
    /// 新的自定义班次代码，最长 10 个字符，同一门店中不能与现有班次映射同名。启用自动加班时不得含加号。
    /// </summary>
    [MaxLength(SirloinArrangementConst.MaxUserDefinedItemNameLength)]
    public required string Name { get; set; }
}

/// <summary>
/// 删除既有班次映射。$type 传 delete，只读取 id。该映射不在当前配置中时视为无操作。
/// </summary>
[Serializable]
public class DeleteMapItemDto : UpsertMapItemDto
{
    /// <summary>
    /// 要删除的站内班次映射 GUID，取自配置详情的 mapItems 中对应记录的 id。
    /// </summary>
    public required Guid Id { get; set; }
}
