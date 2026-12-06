namespace Sirloin.Arrangements;

/// <summary>
/// 从Excel排班表的自定义班次映射到休假
/// </summary>
public class OffItem : Entity<Guid>
{
    [StringLength(SirloinArrangementConst.MaxUserDefinedItemNameLength)]
    public required string Name { get; init; }

    public required Guid ArrangementId { get; init; }
    
    public OffItem(Guid id) : base(id){}
    
    [UsedImplicitly]
    private OffItem() {}
}