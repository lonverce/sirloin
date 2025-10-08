using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;

namespace Sirloin;

public class CreateSessionByUserRequest
{
    [EmailAddress]
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
}