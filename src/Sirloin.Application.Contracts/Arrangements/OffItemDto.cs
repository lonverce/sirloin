using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 休假代码映射。继承的 id 是站内休假映射 GUID，用于删除这条映射。
/// </summary>
[Serializable]
public class OffItemDto : EntityDto<Guid>
{
    /// <summary>
    /// 前端排班表中代表休假的自定义代码。匹配到该代码时，可在上传请求中用 null 表示对应日期。
    /// </summary>
    public required string Name { get; set; }
}