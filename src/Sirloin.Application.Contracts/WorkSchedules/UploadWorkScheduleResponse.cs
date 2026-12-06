using System;

namespace Sirloin;

/// <summary>
/// 中智返回的排班保存结果，包含实际提交账号、目标门店和提交次数。
/// </summary>
[Serializable]
public class UploadWorkScheduleResponse
{
    /// <summary>
    /// 此次实际登录中智并提交排班的员工账号，取自当前 Sirloin 用户的绑定信息。
    /// </summary>
    public required string UseStaffAccount { get; set; }

    /// <summary>
    /// 上游确认保存排班的门店名称。
    /// </summary>
    public required string StoreName { get; set; }

    /// <summary>
    /// 上游返回的本次排班保存次数，用于展示该门店的提交结果。
    /// </summary>
    public int SaveCount { get; set; }
}