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
        var now = DateTime.Now;

        if (Year < now.Year || Year > now.Year+1)
        {
            yield return new ValidationResult("不支持上传此年份的排班");
            yield break;
        }

        var baseNow = new DateTime(now.Year, now.Month, 1);

        if(now.Day > 23)
        {
            baseNow = baseNow.AddMonths(1);
        }

        var nextMonth = baseNow.AddMonths(1);

        var target = new DateTime(Year, Month, 1);

        if(!(target.Year == baseNow.Year && target.Month == baseNow.Month) && !(target.Year == nextMonth.Year && target.Month == nextMonth.Month))
        {
            yield return new ValidationResult("不支持上传此年月的排班");
            yield break;
        }

        if(PersonalSchedules.Count == 0)
        {
            yield return new ValidationResult("没有上传任何排班数据");
            yield break;
        }

        var daysInMonth = DateTime.DaysInMonth(Year, Month);

        foreach(var schedule in PersonalSchedules)
        {
            if(schedule.Items.Count != daysInMonth)
            {
                yield return new ValidationResult($"员工({schedule.StaffId})的排班项数量不正确，应为 {daysInMonth} 项");
                // yield break;
            }
        }
        
        //yield return ValidationResult.Success;
    }
}
