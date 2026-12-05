using System.Collections.Generic;
using System.Linq;
using Riok.Mapperly.Abstractions;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.Mapperly;

namespace Sirloin;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinAccountToAccountDtoMapper : MapperBase<SirloinAccount, AccountDto>
{
    public override partial AccountDto Map(SirloinAccount source);
    public override partial void Map(SirloinAccount source, AccountDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinUserToUserDtoMapper : MapperBase<SirloinUser, UserDto>
{
    public override partial UserDto Map(SirloinUser source);
    public override partial void Map(SirloinUser source, UserDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinSessionToSessionDtoMapper : MapperBase<SirloinSession, SessionDto>
{
    [MapPropertyFromSource(nameof(SessionDto.Role), Use = nameof(MapRole))]
    public override partial SessionDto Map(SirloinSession source);
    [MapPropertyFromSource(nameof(SessionDto.Role), Use = nameof(MapRole))]
    public override partial void Map(SirloinSession source, SessionDto destination);

    private static string MapRole(SirloinSession source) => source.GetRole();
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class SirloinSessionToVerifyingSessionDtoMapper : MapperBase<SirloinSession, VerifyingSessionDto>
{
    public override partial VerifyingSessionDto Map(SirloinSession source);
    public override partial void Map(SirloinSession source, VerifyingSessionDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class ArrangementToArrangementDtoMapper : MapperBase<Arrangement, ArrangementDto>
{
    [MapPropertyFromSource(nameof(ArrangementDto.Staffs), Use = nameof(MapStaffs))]
    public override partial ArrangementDto Map(Arrangement source);
    [MapPropertyFromSource(nameof(ArrangementDto.Staffs), Use = nameof(MapStaffs))]
    public override partial void Map(Arrangement source, ArrangementDto destination);

    private static List<StaffDto> MapStaffs(Arrangement source) => source.GetStaffs().Select(staff => new StaffDto { Id = staff.Id, Name = staff.Name }).ToList();
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class ArrangementToArrangementListDtoMapper : MapperBase<Arrangement, ArrangementListDto>
{
    [MapPropertyFromSource(nameof(ArrangementListDto.Staffs), Use = nameof(MapStaffs))]
    public override partial ArrangementListDto Map(Arrangement source);
    [MapPropertyFromSource(nameof(ArrangementListDto.Staffs), Use = nameof(MapStaffs))]
    public override partial void Map(Arrangement source, ArrangementListDto destination);

    private static List<StaffDto> MapStaffs(Arrangement source) => source.GetStaffs().Select(staff => new StaffDto { Id = staff.Id, Name = staff.Name }).ToList();
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class BaseItemToBaseItemDtoMapper : MapperBase<BaseItem, BaseItemDto>
{
    public override partial BaseItemDto Map(BaseItem source);
    public override partial void Map(BaseItem source, BaseItemDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class MapItemToMapItemDtoMapper : MapperBase<MapItem, MapItemDto>
{
    public override partial MapItemDto Map(MapItem source);
    public override partial void Map(MapItem source, MapItemDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class OffItemToOffItemDtoMapper : MapperBase<OffItem, OffItemDto>
{
    public override partial OffItemDto Map(OffItem source);
    public override partial void Map(OffItem source, OffItemDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class StaffToStaffDtoMapper : MapperBase<Staff, StaffDto>
{
    public override partial StaffDto Map(Staff source);
    public override partial void Map(Staff source, StaffDto destination);
}

