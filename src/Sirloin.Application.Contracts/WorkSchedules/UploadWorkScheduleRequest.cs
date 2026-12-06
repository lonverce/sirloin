using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Sirloin;

/// <summary>
/// 提交指定月份、门店和人员的排班到中智。每位员工的记录须覆盖该月所有自然日。
/// </summary>
[Serializable]
public class UploadWorkScheduleRequest : IValidatableObject
{
    /// <summary>
    /// 排班目标年份，允许 2025 至 2084。与 month 组成的年月还必须通过该接口的可上传月份检查。
    /// </summary>
    [Range(2025, 2084)]
    public int Year { get; set; }
    
    /// <summary>
    /// 排班目标月份，1 至 12。只允许服务器明日所在月及其下一个自然月。
    /// </summary>
    [Range(1, 12)]
    public int Month { get; set; }
    
    /// <summary>
    /// 中智门店 ID，取自门店排班详情的 storeId，与 brand 一起选择目标门店。
    /// </summary>
    public required string StoreId { get; set; }
    
    /// <summary>
    /// 中智品牌标识，取自同一条门店排班详情的 brand。
    /// </summary>
    public required string Brand { get; set; }
    
    /// <summary>
    /// 门店员工的月排班列表，至少包含一个员工。每个 staffId 只提交一份月排班。
    /// </summary>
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
