using System.ComponentModel.DataAnnotations;
using Sirloin.Accounts;

namespace Sirloin.Users;

public class CreateUserRequest
{
    [MaxLength(SirloinAccountConst.MaxNameLength)]
    public required string AccountName { get; set; }
    
    [MaxLength(SirloinAccountConst.MaxEmailLength)]
    public required string EmailAddress { get; set; }
    
    [MaxLength(SirloinUserConst.MaxNameLength)]
    public required string UserDisplayName { get; set; }
    
    [MaxLength(SirloinUserConst.MaxStaffAccountLength)]
    public required string StaffAccount { get; set; }
    
    public bool? Disabled { get; set; }
}