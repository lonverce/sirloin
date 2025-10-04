using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin.Accounts;

public class SirloinAccountDto : EntityDto<Guid>
{
    public required string Name { get; set; }
    
    public required string EmailAddress { get; set; }
    
    public bool Disabled { get; set; }
}