using System;
using System.Collections.Generic;

namespace Sirloin;

[Serializable]
public class UpdateArrangementRequest
{
    public required List<UpsertMapItemDto> MapItems { get; set; }
    
    public required List<UpsertOffItemDto> OffItems { get; set; }
}
