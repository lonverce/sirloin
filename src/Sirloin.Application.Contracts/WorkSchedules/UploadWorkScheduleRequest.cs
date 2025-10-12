using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Sirloin;

[Serializable]
public class UploadWorkScheduleRequest
{
    [Range(2025, 2084)]
    public int Year { get; set; }
    
    [Range(1, 12)]
    public int Month { get; set; }
    
    public required string StoreId { get; set; }
    
    public required string Brand { get; set; }
    
    public required List<StaffWorkScheduleDto> PersonalSchedules { get; set; }
}