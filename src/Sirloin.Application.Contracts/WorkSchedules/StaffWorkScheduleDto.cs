using System;
using System.Collections.Generic;

namespace Sirloin;

/// <summary>
/// 一位员工在目标月份的逐日排班。
/// </summary>
[Serializable]
public class StaffWorkScheduleDto
{
    /// <summary>
    /// 中智员工 ID，取自门店配置 staffs 中该员工的 id。列表中每个员工 ID 只能出现一次。
    /// </summary>
    public required string StaffId { get; set; }

    /// <summary>
    /// 中智员工姓名，取自同一条员工记录的 name。
    /// </summary>
    public required string StaffName { get; set; }

    /// <summary>
    /// 按自然日排序，从第 1 日开始，元素数量必须等于目标月份天数。用 null 表示休假，请保留这个日期的位置。
    /// </summary>
    public required List<WorkScheduleItemDto?> Items { get; set; }
}