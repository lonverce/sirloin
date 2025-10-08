using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;
using Sirloin.Users;

namespace Sirloin;

public class CreateUserRequest
{
    [MaxLength(SirloinAccountConst.MaxNameLength)]
    public required string AccountName { get; set; }
    
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
    
    [MaxLength(SirloinUserConst.MaxNameLength)]
    public required string UserDisplayName { get; set; }
    
    [RegularExpression(SirloinUserConst.StaffAccountRegexPattern)]
    public required string StaffAccount { get; set; }
    
    public bool? Disabled { get; set; }
}