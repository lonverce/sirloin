using System;

namespace Sirloin.Loreals;

[Serializable]
public class StoreArrangementRequest
{
    public required string StaffId { get; set; }

    public required string StoreId { get; set; }

    public required string BrandId { get; set; }

    public int Year { get; set; }

    public int Month { get; set; }
}

[Serializable]
public class StoreArrangementResponse
{
    /// <summary>
    /// 是否有额外的新员工
    /// </summary>
    public bool HasAdditionalStaff { get; set; }

    public LorealEmployeeDto[]? AllStaffs { get; set; }

    public EmployeeOffDayResponse? NewStaffRestDay { get; set; }
}