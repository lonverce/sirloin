namespace Sirloin;

/// <summary>
/// 门店员工信息，从当前用户同步到的门店员工名单读取。
/// </summary>
public class StaffDto
{
    /// <summary>
    /// 中智员工 ID，用于上传请求的 staffId。此字段是字符串。
    /// </summary>
    public required string Id { get; set; }
    
    /// <summary>
    /// 中智员工的显示姓名，用于人工核对和填写上传请求的 staffName。
    /// </summary>
    public required string Name { get; set; }
}