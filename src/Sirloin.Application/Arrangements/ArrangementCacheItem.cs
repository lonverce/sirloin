namespace Sirloin.Arrangements;

/// <summary>
/// 排班详情的缓存快照，包含访问校验所需的用户 ID 和组成详情的各项数据。
/// </summary>
public sealed class ArrangementCacheItem
{
    public Guid Id { get; set; }
    public Guid SirloinUserId { get; set; }
    public required string StoreId { get; set; }
    public required string StoreName { get; set; }
    public required string Brand { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime? LastModificationTime { get; set; }
    public required List<BaseItemCacheItem> BaseItems { get; set; }
    public required List<MapItemCacheItem> MapItems { get; set; }
    public required List<OffItemCacheItem> OffItems { get; set; }
    public required List<StaffCacheItem> Staffs { get; set; }
}

/// <summary>
/// 排班缓存中的基本班次，供班次映射引用。
/// </summary>
public sealed class BaseItemCacheItem
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string From { get; set; }
    public required string To { get; set; }
    public bool IsShared { get; set; }
    public required string ExternalId { get; set; }
}

/// <summary>
/// 排班缓存中的自定义班次映射。通过 BaseItemId 关联基本班次，避免重复缓存该班次的详情。
/// </summary>
public sealed class MapItemCacheItem
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public Guid BaseItemId { get; set; }
    public float? PreOt { get; set; }
    public float? PostOt { get; set; }
    public bool SupportAutoAdd { get; set; }
    public bool IsAutoAddByPost { get; set; }
}

/// <summary>
/// 排班缓存中的休假代码映射。
/// </summary>
public sealed class OffItemCacheItem
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
}

/// <summary>
/// 排班缓存中的员工标识和显示姓名，由领域对象解析员工名单后写入。
/// </summary>
public sealed class StaffCacheItem
{
    public required string Id { get; set; }
    public required string Name { get; set; }
}
