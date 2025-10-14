using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Sirloin.Loreals;

[Serializable]
public class UpdateEmployeeOffDayItemRequest
{
    [JsonPropertyName("id")] public required string Id { get; set; }

    [JsonPropertyName("restWeeks")] public List<string> RestWeeks { get; set; } = [];

    [JsonPropertyName("restDays")] public List<string> RestDays { get; set; } = [];
}

[Serializable]
public class UpdateEmployeeOffDayRequest : StoreArrangementRequest
{
    public required List<UpdateEmployeeOffDayItemRequest> Items { get; set; }

    public required string[] InWorkStaffs { get; set; }
}

[Serializable]
public class Step6FreeDayDto
{
    [JsonPropertyName("empNo")]
    public required string StaffId { get; set; }
        
    [JsonPropertyName("Days")]
    public required string Days { get; set; }
}

[Serializable]
public class UpdateEmployeeRestTimeRequest : StoreArrangementRequest
{
    public required string[] InWorkStaffs { get; set; }

    public required LorealWeekdayDto[] PromotionDays { get; set; }
        
    public required Step6FreeDayDto[] FreeDays { get; set; }
}

[Serializable]
public class CommitWorkShiftRequest : StoreArrangementRequest
{
    public required string SubmitType { get; set; }

    public required string[] InWorkStaffs { get; set; }

    public required IReadOnlyDictionary<string, IReadOnlyCollection<EmployeeArrangeItem>> WorkShift { get; set; }
}