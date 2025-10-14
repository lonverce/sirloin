using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Sirloin.Loreals;

public class LorealClient
{
    public const string Host = "dearhomie.lorealchina.com";

    public const string BaseAddress = "https://" + Host;

    public const string PageUrl = "/AllInOnePage.aspx";

    public const string Step1Url = PageUrl + "/step1_Commit";

    public const string Step2Url = PageUrl + "/step2_Commit";

    public const string Step3Url = PageUrl + "/step3_Commit";

    public const string Step4Url = PageUrl + "/step4_Commit";

    public const string Step5Url = PageUrl + "/step5_Commit";

    public const string Step6Url = PageUrl + "/step6_Commit";

    public const string Step7Url = PageUrl + "/step7_CommitWorkShift";

    public const string AddStep1Url = PageUrl + "/AddStep1_Commit";

    public const string AddStep2Url = PageUrl + "/AddStep2_Commit";

    private readonly HttpClient _http;

    private const string Delimiter = ",";

    public LorealClient()
    {
        var httpHandler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = true,
        };

        _http = new HttpClient(httpHandler)
        {
            BaseAddress = new Uri(BaseAddress)
        };
    }

    /// <summary>
    /// 登陆
    /// </summary>
    /// <param name="cid">账号</param>
    /// <param name="cancellation"></param>
    /// <returns>门店列表</returns>
    public async Task<LorealStoreDto[]> LoginAsync(string cid, CancellationToken cancellation = default)
    {
        using var response = await _http.PostAsJsonAsync(Step1Url, new
        {
            cid,
        }, SerializerOptions, cancellation);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadLorealResponseWithStringDataAsync<LorealStoreDto[]>(cancellation);
    }

    /// <summary>
    /// 确认排班中的门店
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns>门店下的人员列表</returns>
    public async Task<StoreArrangementResponse> ArrangeStoreAsync(StoreArrangementRequest request,
        CancellationToken cancellation = default)
    {
        using var response = await _http.PostAsJsonAsync(Step2Url, new
        {
            cid = request.StaffId,
            brandNo = request.BrandId,
            storeNo = request.StoreId,
            year = request.Year.ToString(),
            month = request.Month.ToString()
        }, SerializerOptions, cancellation);

        response.EnsureSuccessStatusCode();
        var apiResult =
            await response.Content.ReadLorealApiResultAsync<JsonDocument, LorealStep2ApiResult>(cancellation);

        if (apiResult.NeedAddWorkShift == true)
        {
            return new StoreArrangementResponse
            {
                HasAdditionalStaff = true,
                NewStaffRestDay = apiResult.Data.Deserialize<EmployeeOffDayResponse>()!
            };
        }

        var data = JsonSerializer.Deserialize<LorealEmployeeDto[]>(apiResult.Data.Deserialize<string>()!);
        return new StoreArrangementResponse
        {
            HasAdditionalStaff = false,
            AllStaffs = data
        };
    }

    public static readonly JsonSerializerOptions SerializerOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public async Task<EmployeeRestTimeResponse> AddStep1CommitAsync(AddStep1CommitRequest request,
        CancellationToken cancellation = default)
    {
        var data = JsonSerializer.Serialize(request.Data.Select(pair => new
        {
            id = pair.Key,
            restWeeks = Array.Empty<string>(),
            restDays = pair.Value
        }).ToArray(), SerializerOptions);

        var req = new
        {
            cid = request.StaffId,
            storeNo = request.StoreId,
            year = request.Year.ToString(),
            month = request.Month.ToString(),
            employees = string.Join(",", request.Data.Keys),
            AddStep1Data = data
        };

        using var response = await _http.PostAsJsonAsync(AddStep1Url, req, SerializerOptions, cancellation);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadLorealResponseWithJsonDataAsync<EmployeeRestTimeResponse>(cancellation);
    }

    public async Task<PreArrangementResponse> AddStep2CommitAsync(AddStep2CommitRequest request,
        CancellationToken cancellation = default)
    {
        var req = new
        {
            cid = request.StaffId,
            brandNo = request.BrandId,
            storeNo = request.StoreId,
            year = request.Year.ToString(),
            month = request.Month.ToString(),
            employees = string.Join(",", request.Employees)
        };

        using var response = await _http.PostAsJsonAsync(AddStep2Url, req, SerializerOptions, cancellation);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadLorealResponseWithJsonDataAsync<PreArrangementResponse>(cancellation);
    }

    /// <summary>
    /// 确认参与排班的门店员工
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns>促销日列表</returns>
    public async Task<LorealWeekdayDto[]> ArrangeEmployeesAsync(EmployeeArrangementRequest request,
        CancellationToken cancellation = default)
    {
        var req = new
        {
            cid = request.StaffId,
            brandNo = request.BrandId,
            storeNo = request.StoreId,
            year = request.Year.ToString(),
            month = request.Month.ToString(),
            step3Data = JsonSerializer.Serialize(new
            {
                NotInWork = string.Join(Delimiter, request.NotInWorkList),
                InWork = string.Join(Delimiter, request.InWorkList),
            }, SerializerOptions)
        };

        using var response = await _http.PostAsJsonAsync(Step3Url, req, SerializerOptions, cancellation);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadLorealResponseWithStringDataAsync<LorealWeekdayDto[]>(cancellation);
    }

    /// <summary>
    /// 更新当月促销日
    /// </summary>
    /// <returns></returns>
    public async Task<EmployeeOffDayResponse> UpdatePromotionDayAsync(UpdatePromotionDayRequest request,
        CancellationToken cancellation = default)
    {
        var pList = GetPList(request.PromotionDayList, request.Year, request.Month);
        if(pList.Length > 0)
        {
            throw new LorealException("当前促销日列表有值");
        }

        var req = new
        {
            cid = request.StaffId,
            brandNo = request.BrandId,
            storeNo = request.StoreId,
            year = request.Year.ToString(),
            month = request.Month.ToString(),
            employees = string.Join(Delimiter, request.InWorkStaffs),
            step4Data = string.Join(Delimiter, pList)
        };

        using var response = await _http.PostAsJsonAsync(Step4Url, req, SerializerOptions, cancellation);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadLorealResponseWithJsonDataAsync<EmployeeOffDayResponse>(cancellation);
    }

    /// <summary>
    /// 更新人员休假配置
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<EmployeeRestTimeResponse> UpdateEmployeeOffDayAsync(UpdateEmployeeOffDayRequest request,
        CancellationToken cancellation = default)
    {
        var req = new
        {
            cid = request.StaffId,
            brandNo = request.BrandId,
            storeNo = request.StoreId,
            year = request.Year.ToString(),
            month = request.Month.ToString(),
            employees = string.Join(Delimiter, request.InWorkStaffs),
            step5Data = JsonSerializer.Serialize(request.Items, SerializerOptions)
        };

        using var response = await _http.PostAsJsonAsync(Step5Url, req, SerializerOptions, cancellation);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadLorealResponseWithJsonDataAsync<EmployeeRestTimeResponse>(cancellation);
    }

    /// <summary>
    /// 更新人员补休配置
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    public async Task<PreArrangementResponse> UpdateEmployeeRestTimeAsync(UpdateEmployeeRestTimeRequest request,
        CancellationToken cancellation = default)
    {
        var req = new
        {
            cid = request.StaffId,
            brandNo = request.BrandId,
            storeNo = request.StoreId,
            year = request.Year.ToString(),
            month = request.Month.ToString(),
            employees = string.Join(Delimiter, request.InWorkStaffs),
            promotionDay = string.Join(Delimiter, GetPList(request.PromotionDays, request.Year, request.Month)),
            step6FreeDays = JsonSerializer.Serialize(request.FreeDays)
        };

        using var response = await _http.PostAsJsonAsync(Step6Url, req, SerializerOptions, cancellation);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadLorealResponseWithJsonDataAsync<PreArrangementResponse>(cancellation);
    }

    /// <summary>
    /// 提交排班
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    public async Task<CommitWorkShiftResponse> CommitWorkShiftAsync(CommitWorkShiftRequest request,
        CancellationToken cancellation = default)
    {
        var data = request.WorkShift
            .ToDictionary(
                pair => pair.Key,
                pair => SerializeArrangeItems(pair.Value));

        var expatriates = request.WorkShift
            .ToDictionary(pair => pair.Key, _ => Array.Empty<string>());
            
        var req = new
        {
            cid = request.StaffId,
            brandNo = request.BrandId,
            storeNo = request.StoreId,
            year = request.Year.ToString(),
            month = request.Month.ToString(),
            employees = string.Join(Delimiter, request.InWorkStaffs),
            sType = request.SubmitType,
            step7Data = JsonSerializer.Serialize(data, SerializerOptions),
            dataWaiCuShopInfo = JsonSerializer.Serialize(expatriates, SerializerOptions),
        };

        using var response = await _http.PostAsJsonAsync(Step7Url, req, SerializerOptions, cancellation);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadLorealResponseWithJsonDataAsync<CommitWorkShiftResponse>(cancellation);
    }

    private static string SerializeArrangeItems(IReadOnlyCollection<EmployeeArrangeItem> items)
    {
        return string.Join("|", items.AsEnumerable());
    }

    private static int[] GetPList(LorealWeekdayDto[] promotionDays, int year, int month)
    {
        return promotionDays
            .Where(p => p.Year == year && p.Month == month)
            .Select((p, i) => new { day = i + 1, config = p })
            .Where(p => p.config.Selected)
            .Select(p => p.day)
            .ToArray()!;
    }
}