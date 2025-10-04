using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;

namespace Sirloin.Sessions;

public class CreateSessionByAdminRequest
{
    [EmailAddress]
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
    
    [MaxLength(50)]
    public required string Password { get; set; }
}