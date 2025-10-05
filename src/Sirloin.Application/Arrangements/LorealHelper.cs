using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Sirloin.Loreals;

namespace Sirloin.Arrangements;

public class LorealHelper
{
    public static async IAsyncEnumerable<(LorealStoreDto, PreArrangementResponse)> GetBasicAsync(
        string staffAccount, DateTime now,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var clt = new LorealClient();

        if (now.Day >= 23)
        {
            now = now.AddMonths(1);
        }

        var year = now.Year;
        var month = now.Month;

        var stores = await clt.LoginAsync(staffAccount, cancellationToken);

        foreach (var store in stores)
        {
            // var storeName = $"{store.Brand}-{store.Name}";
            // var storeId = store.Id;
            // string staffName;
            // WorkShiftItemDto[] workShiftItems;

            var r1 = await clt.ArrangeStoreAsync(new StoreArrangementRequest
            {
                StaffId = staffAccount,
                Year = year,
                Month = month,
                StoreId = store.Id,
                BrandId = store.Brand,
            }, cancellationToken);

            if (r1.HasAdditionalStaff)
            {
                var newStaffOffDay = r1.NewStaffRestDay!;
                var dic = newStaffOffDay
                    .Employees
                    .ToDictionary(emp => emp.Id, _ => Array.Empty<string>());

                var response = await clt.AddStep1CommitAsync(new AddStep1CommitRequest
                {
                    StaffId = staffAccount,
                    Year = year,
                    Month = month,
                    StoreId = store.Id,
                    BrandId = store.Brand,
                    Data = dic
                }, cancellationToken);

                var preArrangement = await clt.AddStep2CommitAsync(new AddStep2CommitRequest
                {
                    StaffId = staffAccount,
                    Year = year,
                    Month = month,
                    StoreId = store.Id,
                    BrandId = store.Brand,
                    Employees = response.Employees.Select(dto => dto.StaffId).ToList(),
                }, cancellationToken);

                // staffName = preArrangement.StaffArrangements.First(dto => dto.StaffId == staffAccount).StaffName;
                // workShiftItems = preArrangement.WorkShift;
                yield return (store, preArrangement);
            }
            else
            {
                var inWorkList = r1.AllStaffs!
                    .Where(s => !s.NotInWork)
                    .Select(s => s.Id)
                    .ToArray();

                // 6. 提交参与排班的人员列表
                var promotionDays = await clt.ArrangeEmployeesAsync(new EmployeeArrangementRequest
                {
                    StaffId = staffAccount,
                    Year = year,
                    Month = month,
                    StoreId = store.Id,
                    BrandId = store.Brand,
                    InWorkList = inWorkList,
                    NotInWorkList = r1.AllStaffs!.Where(s => s.NotInWork)
                        .Select(s => s.Id)
                        .ToArray(),
                }, cancellationToken);

                var pList = GetPList(promotionDays, month);

                // 7.提交促销日配置, 并获取人员的休假配置
                var offDayResponse = await clt.UpdatePromotionDayAsync(new UpdatePromotionDayRequest
                {
                    StaffId = staffAccount,
                    Year = year,
                    Month = month,
                    StoreId = store.Id,
                    BrandId = store.Brand,
                    InWorkStaffs = inWorkList.ToArray(),
                    DayList = pList
                }, cancellationToken);

                var step5Req = offDayResponse.Employees.Select(emp =>
                {
                    var days = emp.RestDay.Split(',').ToList();
                    return new UpdateEmployeeOffDayItemRequest
                    {
                        Id = emp.Id,
                        RestDays = days,
                    };
                }).ToList();

                // 正常休假
                var restTimeResponse = await clt.UpdateEmployeeOffDayAsync(new UpdateEmployeeOffDayRequest
                {
                    StaffId = staffAccount,
                    Year = year,
                    Month = month,
                    StoreId = store.Id,
                    BrandId = store.Brand,
                    InWorkStaffs = inWorkList.ToArray(),
                    Items = step5Req,
                }, cancellationToken);

                // 调休假
                var preArrange = await clt.UpdateEmployeeRestTimeAsync(new UpdateEmployeeRestTimeRequest
                {
                    StaffId = staffAccount,
                    Year = year,
                    Month = month,
                    StoreId = store.Id,
                    BrandId = store.Brand,
                    InWorkStaffs = restTimeResponse.Employees.Select(dto => dto.StaffId).ToArray(),
                    PromotionDays = pList,
                    FreeDays = restTimeResponse.Employees.Select(e => new Step6FreeDayDto()
                    {
                        StaffId = e.StaffId,
                        Days = e.FreeDays
                    }).ToArray()
                }, cancellationToken);

                yield return (store, preArrange);
            }
        }
    }

    public static int[] GetPList(LorealWeekdayDto[] promotionDays, int month)
    {
        return promotionDays
            .Where(p => p.Month == month)
            .Select((p, i) => new { day = i + 1, config = p })
            .Where(p => p.config.Selected)
            .Select(p => p.day)
            .ToArray()!;
    }
}