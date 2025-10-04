using AutoMapper;
using Sirloin.Accounts;
using Sirloin.Sessions;
using Sirloin.Users;

namespace Sirloin;

public class SirloinApplicationAutoMapperProfile : Profile
{
    public SirloinApplicationAutoMapperProfile()
    {
        /* You can configure your AutoMapper mapping configuration here.
         * Alternatively, you can split your mapping configurations
         * into multiple profile classes for a better organization. */
        CreateMap<SirloinAccount, SirloinAccountDto>();
        CreateMap<SirloinUser, SirloinUserDto>();
        CreateMap<SirloinSession, SirloinSessionDto>();
        CreateMap<SirloinSession, SirloinVerifyingSessionDto>();
    }
}
