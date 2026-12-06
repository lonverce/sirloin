using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Sirloin.Sessions;

namespace Sirloin.Endpoints;

internal static class WorkScheduleEndpoints
{
    internal static void Map(RouteGroupBuilder userApi)
    {
        userApi.MapPost("/schedules", CreateAsync)
            .WithTags("WorkSchedule")
            .RequireAuthorization(new AuthorizeAttribute { Roles = SirloinSessionConst.UserRole });
    }

    /// <summary>
    /// 提交指定门店和月份的人员排班到中智。
    /// </summary>
    /// <remarks>
    /// 需要 User 角色的 Bearer JWT。先同步并查询门店排班详情，使用详情中的门店、品牌、员工 ID 和中智基本班次 ID 组装整月数据。可上传服务器明日所在月及其后一个月，超出窗口返回 SE:InvalidUploadDate，员工列表为空返回 SE:NoPersonSchedule。每位员工每天一项，休假为 null，员工 ID 不应重复。示例使用闰年二月演示日数组，实际请求请换成当前允许的年月并按该月天数填写。该操作会向中智写入休假及班次，遇到失败或超时应核对上游结果再决定是否重试。若基础班次变更，先重新同步。
    /// </remarks>
    /// <param name="request">门店、年月以及非空的员工整月排班列表。月数组的长度必须与实际天数一致。</param>
    /// <param name="appService">月排班应用服务。</param>
    /// <param name="cancellationToken">服务端请求取消信号。</param>
    /// <response code="200">返回实际提交账号、上游门店名称以及保存次数。</response>
    /// <response code="400">请求格式、年月范围、加班范围或月数组长度不符合要求。</response>
    /// <response code="401">缺少有效 JWT。</response>
    /// <response code="403">角色不匹配、业务月份不允许、没有人员排班，或上游业务校验拒绝。</response>
    private static async Task<UploadWorkScheduleResponse> CreateAsync(
        [FromServices] IWorkScheduleAppService appService,
        [FromBody] UploadWorkScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        return await appService.UploadAsync(request, cancellationToken);
    }
}
