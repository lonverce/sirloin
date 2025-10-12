using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

[Serializable]
public class ArrangementListDto: EntityDto<Guid>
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
    
    /// <summary>
    /// 是否已禁用
    /// </summary>
    public bool Disabled { get; set; }
    
    public required List<StaffDto> Staffs { get; set; }
    
    public required DateTime CreationTime { get; set; }
    
    public DateTime? LastModificationTime { get; set; }
}