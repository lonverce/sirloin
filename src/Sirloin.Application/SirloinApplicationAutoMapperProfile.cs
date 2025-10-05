using AutoMapper;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Sessions;
using Sirloin.Users;

namespace Sirloin;

public class SirloinApplicationAutoMapperProfile : Profile
{
    public SirloinApplicationAutoMapperProfile()
    {
        CreateMap<SirloinAccount, SirloinAccountDto>();
        CreateMap<SirloinUser, SirloinUserDto>();
        CreateMap<SirloinSession, SirloinSessionDto>();
        CreateMap<SirloinSession, SirloinVerifyingSessionDto>();
        
        CreateMap<Arrangement, ArrangementDto>();
        CreateMap<Arrangement, ArrangementListDto>();
        CreateMap<BaseItem, BaseItemDto>();
        CreateMap<MapItem, MapItemDto>();
        CreateMap<OffItem, OffItemDto>();
    }
}
