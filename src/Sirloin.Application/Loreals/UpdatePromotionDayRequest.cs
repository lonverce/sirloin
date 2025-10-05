using System;

namespace Sirloin.Loreals;

[Serializable]
public class UpdatePromotionDayRequest : StoreArrangementRequest
{
    public required int[] DayList { get; set; }

    public required string[] InWorkStaffs { get; set; }
}