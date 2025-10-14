using System;

namespace Sirloin;

[Serializable]
public class UploadWorkScheduleResponse
{
    public required string UseStaffAccount { get; set; }

    public required string StoreName { get; set; }

    public int SaveCount { get; set; }
}