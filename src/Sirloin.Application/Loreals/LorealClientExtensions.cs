namespace Sirloin.Loreals;

public sealed record LorealStoreBasicInfo(LorealStoreDto Store, LorealEmployeeDto[] Employees, PreArrangementResponse PreArrangement);

public static class LorealClientExtensions
{
    public static async IAsyncEnumerable<LorealStoreBasicInfo> GetBasicAsync(this LorealClient clt,
        string staffAccount, DateTime now,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (now.Day >= 23)
        {
            now = now.AddMonths(1);
        }

        var year = now.Year;
        var month = now.Month;

        var stores = await clt.LoginAsync(staffAccount, cancellationToken);

        foreach (var store in stores)
        {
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
                    Employees = [.. response.Employees.Select(dto => dto.StaffId)],
                }, cancellationToken);
                
                yield return new LorealStoreBasicInfo(store, r1.AllStaffs ?? [], preArrangement);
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
                    NotInWorkList = [.. r1.AllStaffs!.Where(s => s.NotInWork).Select(s => s.Id)],
                }, cancellationToken);

                // 7.提交促销日配置, 并获取人员的休假配置
                var offDayResponse = await clt.UpdatePromotionDayAsync(new UpdatePromotionDayRequest
                {
                    StaffId = staffAccount,
                    Year = year,
                    Month = month,
                    StoreId = store.Id,
                    BrandId = store.Brand,
                    InWorkStaffs = [.. inWorkList],
                    PromotionDayList = promotionDays,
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
                    InWorkStaffs = [.. inWorkList],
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
                    InWorkStaffs = [.. restTimeResponse.Employees.Select(dto => dto.StaffId)],
                    PromotionDays = promotionDays,
                    FreeDays = [.. restTimeResponse.Employees.Select(e => new Step6FreeDayDto()
                    {
                        StaffId = e.StaffId,
                        Days = e.FreeDays
                    })]
                }, cancellationToken);

                yield return new LorealStoreBasicInfo(store, r1.AllStaffs ?? [], preArrange);
            }
        }
    }
}