using System;

namespace Sirloin.Loreals;

[Serializable]
public class EmployeeArrangeItem
{
    public int Day { get; set; }

    public required string BaseId { get; set; }

    public float? PreOverTime { get; set; }

    public float? OverTime { get; set; }

    public override string ToString()
    {
        return $"{Day},{BaseId},{PreOverTime ?? 0:F1},{OverTime ?? 0:F1}";
    }
}