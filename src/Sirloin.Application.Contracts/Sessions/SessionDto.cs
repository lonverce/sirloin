using System;
using Sirloin.Sessions;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

[Serializable]
public class SessionDto : EntityDto<Guid>
{
    public required string Role { get; set; }
    
    public Guid SirloinAccountId { get; set; }
    
    public SirloinSessionCreateType CreateType { get; set; }
    
    public SirloinSessionStatus Status { get; set; }
    
    public DateTime CreationTime { get; set; }
    
    public DateTime ExpirationTime { get; set; }
}