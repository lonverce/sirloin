namespace Sirloin;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinAccountToCacheItemMapper : MapperBase<SirloinAccount, SirloinAccountCacheItem>
{
    public override partial SirloinAccountCacheItem Map(SirloinAccount source);
    public override partial void Map(SirloinAccount source, SirloinAccountCacheItem destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinAccountCacheItemToDtoMapper : MapperBase<SirloinAccountCacheItem, AccountDto>
{
    public override partial AccountDto Map(SirloinAccountCacheItem source);
    public override partial void Map(SirloinAccountCacheItem source, AccountDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinUserToCacheItemMapper : MapperBase<SirloinUser, SirloinUserCacheItem>
{
    public override partial SirloinUserCacheItem Map(SirloinUser source);
    public override partial void Map(SirloinUser source, SirloinUserCacheItem destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinUserCacheItemToDtoMapper : MapperBase<SirloinUserCacheItem, UserDto>
{
    public override partial UserDto Map(SirloinUserCacheItem source);
    public override partial void Map(SirloinUserCacheItem source, UserDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinSessionToCacheItemMapper : MapperBase<SirloinSession, SirloinSessionCacheItem>
{
    [MapPropertyFromSource(nameof(SirloinSessionCacheItem.Role), Use = nameof(MapRole))]
    public override partial SirloinSessionCacheItem Map(SirloinSession source);

    [MapPropertyFromSource(nameof(SirloinSessionCacheItem.Role), Use = nameof(MapRole))]
    public override partial void Map(SirloinSession source, SirloinSessionCacheItem destination);

    private static string MapRole(SirloinSession source) => source.GetRole();
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinSessionCacheItemToDtoMapper : MapperBase<SirloinSessionCacheItem, SessionDto>
{
    public override partial SessionDto Map(SirloinSessionCacheItem source);
    public override partial void Map(SirloinSessionCacheItem source, SessionDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class ArrangementToCacheItemMapper : MapperBase<Arrangement, ArrangementCacheItem>
{
    [MapPropertyFromSource(nameof(ArrangementCacheItem.Staffs), Use = nameof(MapStaffs))]
    public override partial ArrangementCacheItem Map(Arrangement source);

    [MapPropertyFromSource(nameof(ArrangementCacheItem.Staffs), Use = nameof(MapStaffs))]
    public override partial void Map(Arrangement source, ArrangementCacheItem destination);

    private static List<StaffCacheItem> MapStaffs(Arrangement source) => source.GetStaffs()
        .Select(staff => new StaffCacheItem { Id = staff.Id, Name = staff.Name })
        .ToList();
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class ArrangementCacheItemToDtoMapper : MapperBase<ArrangementCacheItem, ArrangementDto>
{
    public override partial ArrangementDto Map(ArrangementCacheItem source);
    public override partial void Map(ArrangementCacheItem source, ArrangementDto destination);
}
