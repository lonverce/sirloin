using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

[Serializable]
public class BaseItemDto : EntityDto<Guid>
{
    public required string Name { get; set; }

    public required string From { get; set; }

    public required string To { get; set; }
    
    public bool IsShared { get; set; }

    public required string ExternalId { get; set; }
}