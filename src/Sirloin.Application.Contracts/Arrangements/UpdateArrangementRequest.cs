using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Sirloin.Arrangements;

[Serializable]
public class UpdateArrangementRequest
{
    public required List<UpsertMapItemDto> MapItems { get; set; }
    
    public required List<UpsertOffItemDto> OffItems { get; set; }
}
