using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Sirloin.Arrangements;

[Serializable]
public class UpdateArrangementRequest
{
    public required List<UpsertMapItemDto> MapItems { get; set; }
    
    public required List<UpsertOffItemDto> OffItems { get; set; }
}

[JsonPolymorphic]
[JsonDerivedType(typeof(UpdateMapItemDto), "update")]
[JsonDerivedType(typeof(CreateMapItemDto), "create")]
[JsonDerivedType(typeof(DeleteMapItemDto), "delete")]
public class UpsertMapItemDto
{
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

[Serializable]
public class UpdateMapItemDto : UpsertMapItemDto
{
    public required Guid Id { get; set; }
}

[Serializable]
public class CreateMapItemDto : UpsertMapItemDto
{
    [MaxLength(SirloinArrangementConst.MaxUserDefinedItemNameLength)]
    public required string Name { get; set; }
}

[Serializable]
public class DeleteMapItemDto : UpsertMapItemDto
{
    public required Guid Id { get; set; }
}

[JsonPolymorphic]
[JsonDerivedType(typeof(CreateOffItemDto), "create")]
[JsonDerivedType(typeof(DeleteOffItemDto), "delete")]
public class UpsertOffItemDto
{
    public required string Name { get; set; }
}

[Serializable]
public class CreateOffItemDto : UpsertOffItemDto
{
}

[Serializable]
public class DeleteOffItemDto : UpsertOffItemDto
{
    public required Guid Id { get; set; }
}