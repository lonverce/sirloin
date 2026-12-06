using System;
using System.Collections.Generic;

namespace Sirloin;

/// <summary>
/// 门店配置的增量更新请求。两个数组按顺序处理各自的操作，未列出的映射保留原状。
/// </summary>
[Serializable]
public class UpdateArrangementRequest
{
    /// <summary>
    /// 班次映射操作列表。每项包含字符串 $type，允许 create、update 或 delete。没有改动时传空数组。
    /// </summary>
    public required List<UpsertMapItemDto> MapItems { get; set; }
    
    /// <summary>
    /// 休假映射操作列表。每项包含字符串 $type，允许 create 或 delete。没有改动时传空数组。
    /// </summary>
    public required List<UpsertOffItemDto> OffItems { get; set; }
}
