using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using JetBrains.Annotations;
using Sirloin.Core;
using Sirloin.Users;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Arrangements;

/// <summary>
/// 排班配置
/// </summary>
public class Arrangement: AggregateRoot<Guid>, IHasCreationTime, IHasModificationTime, IIsSirloinUserResource
{
    /// <summary>
    /// 用户Id
    /// </summary>
    public required Guid SirloinUserId { get; init; }
    
    /// <summary>
    /// 门店Id
    /// </summary>
    [MaxLength(SirloinArrangementConst.MaxStoreIdLength)]
    public required string StoreId { get; init; }
    
    /// <summary>
    /// 门店名称
    /// </summary>
    [MaxLength(SirloinArrangementConst.MaxStoreNameLength)]
    public required string StoreName { get; set; }
    
    /// <summary>
    /// 品牌
    /// </summary>
    [MaxLength(SirloinArrangementConst.MaxBrandLength)]
    public required string Brand { get; init; }
    
    /// <summary>
    /// 基本班次
    /// </summary>
    /// <remarks>基本班次的数据是要从中智系统上同步过来的，它其实是一个列表项，里面有早/中/晚/休等等这类的基本班次选项</remarks>
    public List<BaseItem> BaseItems { get; private set; }
    
    /// <summary>
    /// 班表映射项
    /// </summary>
    /// <remarks>
    /// 从Excel排班表的自定义班次映射到系统基本班次<see cref="BaseItems"/>, 比如排班表中可能以字母A表示早班。
    /// </remarks>
    public List<MapItem> MapItems { get; private set; }
    
    /// <summary>
    /// 班表休假映射项
    /// </summary>
    /// <remarks>
    /// 从Excel排班表的自定义班次映射到休假, 比如排班表中可能以字母OFF表示休假。
    /// </remarks>
    public List<OffItem> OffItems { get; private set; }
    
    public required DateTime CreationTime { get; init; }
    
    public DateTime? LastModificationTime { get; [UsedImplicitly]set; }
    
    public bool Disabled { get; set; }

    public Arrangement(Guid id) : base(id)
    {
        BaseItems = [];
        MapItems = [];
        OffItems = [];
    }

    [UsedImplicitly]
    private Arrangement()
    {
        BaseItems = [];
        MapItems = [];
        OffItems = [];
    }

    public List<Staff> GetStaffs()
    {
        var staffListJson = this.GetProperty<string>("Staffs");
        if (string.IsNullOrEmpty(staffListJson))
        {
            return [];
        }
        
        return JsonSerializer.Deserialize<List<Staff>>(staffListJson) ?? [];
    }

    public void SetStaffs(List<Staff> staffs)
    {
        this.SetProperty("Staffs", JsonSerializer.Serialize(staffs));
    }
}