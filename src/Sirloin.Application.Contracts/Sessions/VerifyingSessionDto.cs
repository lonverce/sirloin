using System;
using Sirloin.Sessions;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

[Serializable]
public class VerifyingSessionDto: EntityDto<Guid>
{
    public SirloinSessionStatus Status { get; set; }
    
    public DateTime CreationTime { get; set; }
    
    public DateTime ExpirationTime { get; set; }
}