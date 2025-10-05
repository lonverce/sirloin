using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin.Arrangements;

[Serializable]
public class OffItemDto : EntityDto<Guid>
{
    public required string Name { get; set; }
}