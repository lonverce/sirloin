using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

[Serializable]
public class ArrangementDto : EntityDto<Guid>
{
    /// <summary>
    /// 用户Id
    /// </summary>
    public required Guid SirloinUserId { get; set; }
    
    /// <summary>
    /// 门店Id
    /// </summary>
    public required string StoreId { get; set; }
    
    /// <summary>
    /// 门店名称
    /// </summary>
    public required string StoreName { get; set; }
    
    /// <summary>
    /// 品牌
    /// </summary>
    public required string Brand { get; set; }
    
    public required DateTime CreationTime { get; set; }
    
    public DateTime? LastModificationTime { get; set; }
    
    public required List<BaseItemDto> BaseItems { get; set; }
    
    public required List<MapItemDto> MapItems { get; set; }
    
    public required List<OffItemDto> OffItems { get; set; }
    
    public required List<StaffDto> Staffs { get; set; }
}