using System;
using System.Collections.Generic;

namespace Sirloin;

[Serializable]
public class StaffWorkScheduleDto
{
    /// <summary>
    /// 员工Id
    /// </summary>
    public required string StaffId { get; set; }

    /// <summary>
    /// 员工名称
    /// </summary>
    public required string StaffName { get; set; }

    /// <summary>
    /// 排班项，长度一定要和选定月份的日期数一致
    /// </summary>
    public required List<WorkScheduleItemDto?> Items { get; set; }
}