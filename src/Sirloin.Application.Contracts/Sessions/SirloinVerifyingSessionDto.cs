using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin.Sessions;

[Serializable]
public class SirloinVerifyingSessionDto: EntityDto<Guid>
{
    public SirloinSessionStatus Status { get; set; }
    
    public DateTime CreationTime { get; set; }
    
    public DateTime ExpirationTime { get; set; }
}