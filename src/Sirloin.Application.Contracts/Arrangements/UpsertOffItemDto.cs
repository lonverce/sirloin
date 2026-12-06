using System;
using System.Text.Json.Serialization;

namespace Sirloin;

/// <summary>
/// 休假映射操作的基类。通过字符串 $type 区分 create 和 delete。
/// </summary>
[Serializable]
[JsonPolymorphic]
[JsonDerivedType(typeof(CreateOffItemDto), "create")]
[JsonDerivedType(typeof(DeleteOffItemDto), "delete")]
public class UpsertOffItemDto
{
    /// <summary>
    /// 排班表中的休假代码。创建时用于检查同名并保存。删除时仍需提供此必填字段以满足反序列化，实际删除按 id。
    /// </summary>
    public required string Name { get; set; }
}

/// <summary>
/// 创建一个休假代码。$type 传 create，name 在当前配置的休假映射中必须唯一。
/// </summary>
[Serializable]
public class CreateOffItemDto : UpsertOffItemDto
{
}

/// <summary>
/// 删除一个休假代码。$type 传 delete，提供既有映射的 id 和 name。若 id 已不存在，则视为无操作。
/// </summary>
[Serializable]
public class DeleteOffItemDto : UpsertOffItemDto
{
    /// <summary>
    /// 要删除的站内休假映射 GUID，取自配置详情的 offItems 中对应记录的 id。
    /// </summary>
    public required Guid Id { get; set; }
}