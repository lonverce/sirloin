using System;
using Volo.Abp.Application.Dtos;

namespace Sirloin;

[Serializable]
public class SearchArrangementListRequest : PagedResultRequestDto
{
    public bool? Disabled { get; set; }
}