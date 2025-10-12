using System;
using System.ComponentModel.DataAnnotations;

namespace Sirloin;

/// <summary>
/// 排班项
/// </summary>
[Serializable]
public class WorkScheduleItemDto
{
    /// <summary>
    /// 中智系统的班次Id
    /// </summary>
    public required string BaseItemId { get; set; }
    
    /// <summary>
    /// 早加班
    /// </summary>
    [Range(0.5f, 7.5f)]
    public float? PreOt { get; set; }
    
    /// <summary>
    /// 晚加班
    /// </summary>
    [Range(0.5f, 7.5f)]
    public float? PostOt { get; set; }
}