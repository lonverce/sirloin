using Sirloin.Users;
using System.Security.Claims;

namespace Sirloin.Sessions;

public interface ISessionJwtBuilder
{
    string CreateJwtForUser(SirloinSession session, SirloinUser user);
    
    string CreateJwtForAdmin(SirloinSession session);

    ClaimsIdentity CreateForLocalAdmin();
}