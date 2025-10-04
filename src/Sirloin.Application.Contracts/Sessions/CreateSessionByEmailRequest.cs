using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;

namespace Sirloin.Sessions;

public class CreateSessionByEmailRequest
{
    [EmailAddress]
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
}