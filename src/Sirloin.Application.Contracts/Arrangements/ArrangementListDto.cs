using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

/// <summary>
/// 当前用户可见的门店排班配置列表项。继承的 id 是站内配置 GUID，用于按 ID 查详情。
/// </summary>
[Serializable]
public class ArrangementListDto: EntityDto<Guid>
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
    /// true 表示本次门店同步时该配置不再属于当前用户可用的门店。列表可能返回这些记录。
    /// </summary>
    public bool Disabled { get; set; }
    
    /// <summary>
    /// 门店员工名单。生成上传请求时使用员工对象的 id 作为 staffId，并用 name 作为 staffName。
    /// </summary>
    public required List<StaffDto> Staffs { get; set; }
    
    /// <summary>
    /// 这条站内配置首次创建的时间，使用 JSON 日期时间格式。
    /// </summary>
    public required DateTime CreationTime { get; set; }
    
    /// <summary>
    /// 这条站内配置最近修改时间，使用 JSON 日期时间格式。尚未记录修改时为 null。
    /// </summary>
    public DateTime? LastModificationTime { get; set; }
}