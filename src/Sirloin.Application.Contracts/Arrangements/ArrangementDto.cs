using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 门店排班配置详情。继承的 id 是站内排班配置 GUID，用于查询、修改、删除这条配置。
/// </summary>
[Serializable]
public class ArrangementDto : EntityDto<Guid>
{
    /// <summary>
    /// 排班配置所属的 Sirloin 用户 GUID。用户端根据当前令牌的用户身份筛选配置。
    /// </summary>
    public required Guid SirloinUserId { get; set; }
    
    /// <summary>
    /// 中智门店 ID。上传排班时与此记录的 brand 一起原样提交。
    /// </summary>
    public required string StoreId { get; set; }
    
    /// <summary>
    /// 中智同步的门店名称，用于展示。
    /// </summary>
    public required string StoreName { get; set; }
    
    /// <summary>
    /// 中智品牌标识。与 storeId 一起指定排班上传目标。
    /// </summary>
    public required string Brand { get; set; }
    
    /// <summary>
    /// 这条站内配置首次创建的时间，使用 JSON 日期时间格式。
    /// </summary>
    public required DateTime CreationTime { get; set; }
    
    /// <summary>
    /// 这条站内配置最近修改时间，使用 JSON 日期时间格式。尚未记录修改时为 null。
    /// </summary>
    public DateTime? LastModificationTime { get; set; }
    
    /// <summary>
    /// 这家门店从中智同步的基本班次。配置班次映射引用其站内 id，上传排班则传 externalId。
    /// </summary>
    public required List<BaseItemDto> BaseItems { get; set; }
    
    /// <summary>
    /// 自定义班次代码到基本班次的映射列表，包含固定或自动加班设置。
    /// </summary>
    public required List<MapItemDto> MapItems { get; set; }
    
    /// <summary>
    /// 被配置为休假的自定义代码列表。生成上传请求时，这类日期在员工日数组中用 null 表示。
    /// </summary>
    public required List<OffItemDto> OffItems { get; set; }
    
    /// <summary>
    /// 门店员工名单。生成上传请求时使用员工对象的 id 作为 staffId，并用 name 作为 staffName。
    /// </summary>
    public required List<StaffDto> Staffs { get; set; }
}