using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Sirloin;

[Serializable]
public class UploadWorkScheduleRequest : IValidatableObject
{
    [Range(2025, 2084)]
    public int Year { get; set; }
    
    [Range(1, 12)]
    public int Month { get; set; }
    
    public required string StoreId { get; set; }
    
    public required string Brand { get; set; }
    
    public required List<StaffWorkScheduleDto> PersonalSchedules { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var daysInMonth = DateTime.DaysInMonth(Year, Month);

        foreach(var schedule in PersonalSchedules)
        {
            if(schedule.Items.Count != daysInMonth)
            {
                yield return new ValidationResult($"员工({schedule.StaffId})的排班项数量无法匹配对应月份的自然日数量，应为 {daysInMonth} 项");
            }
        }
    }
}
