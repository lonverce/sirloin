using AutoMapper;
using JetBrains.Annotations;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Sessions;
using Sirloin.Users;

namespace Sirloin;

[UsedImplicitly]
public class SirloinApplicationAutoMapperProfile : Profile
{
    public SirloinApplicationAutoMapperProfile()
    {
        CreateMap<SirloinAccount, AccountDto>();
        CreateMap<SirloinUser, UserDto>();
        CreateMap<SirloinSession, SessionDto>();
        CreateMap<SirloinSession, VerifyingSessionDto>();
        
        CreateMap<Arrangement, ArrangementDto>();
        CreateMap<Arrangement, ArrangementListDto>();
        CreateMap<BaseItem, BaseItemDto>();
        CreateMap<MapItem, MapItemDto>();
        CreateMap<OffItem, OffItemDto>();
        CreateMap<Staff, StaffDto>();
    }
}
