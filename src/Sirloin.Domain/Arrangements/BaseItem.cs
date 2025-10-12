using System;
using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;
using Volo.Abp.Domain.Entities;

namespace Sirloin.Arrangements;

public class BaseItem : Entity<Guid>
{
    public required Guid ArrangementId { get; init; }
    
    [StringLength(SirloinArrangementConst.MaxUserDefinedItemNameLength)] 
    public required string Name { get; set; }

    [StringLength(SirloinArrangementConst.BaseItemTimestampLength)] 
    public required string From { get; set; }

    [StringLength(SirloinArrangementConst.BaseItemTimestampLength)]
    public required string To { get; set; }

    public bool IsShared { get; set; }

    [MaxLength(SirloinArrangementConst.MaxBaseItemExternalIdLength)]
    public required string ExternalId { get; init; }

    public BaseItem(Guid id) : base(id)
    {
    }
    
    [UsedImplicitly]
    private BaseItem(){}
}