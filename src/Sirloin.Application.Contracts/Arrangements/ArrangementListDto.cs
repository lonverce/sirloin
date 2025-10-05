using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin.Arrangements;

[Serializable]
public class ArrangementListDto: EntityDto<Guid>
{
    /// <summary>
    /// 用户Id
    /// </summary>
    public required Guid SirloinUserId { get; set; }
    
    /// <summary>
    /// 员工账号
    /// </summary>
    public required string StaffAccount { get; set; }

    /// <summary>
    /// 员工名称
    /// </summary>
    public required string StaffName { get; set; }
    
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
}