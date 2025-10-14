using System;

namespace Sirloin.Loreals;

[Serializable]
public class UpdatePromotionDayRequest : StoreArrangementRequest
{
    public required string[] InWorkStaffs { get; set; }

    public required LorealWeekdayDto[] PromotionDayList { get; set; }
}