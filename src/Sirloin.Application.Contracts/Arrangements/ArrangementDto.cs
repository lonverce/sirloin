using System;
using System.Collections.Generic;

namespace Sirloin.Arrangements;

[Serializable]
public class ArrangementDto : ArrangementListDto
{
    public required List<BaseItemDto> BaseItems { get; set; }
    
    public required List<MapItemDto> MapItems { get; set; }
    
    public required List<OffItemDto> OffItems { get; set; }
}