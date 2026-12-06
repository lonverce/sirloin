using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Core;
using Sirloin.EntityFrameworkCore;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace Sirloin.Platform;

public class PersistenceTests : SirloinEntityFrameworkCoreTestBase
{
    [Fact]
    public async Task SQLite_roundtrips_accounts_and_arrangements_and_preserves_user_filter()
    {
        var provider = GetRequiredService<IDbContextProvider<SirloinDbContext>>();
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin();
        var db = await provider.GetDbContextAsync();
        var userId = GetRequiredService<ICurrentUser>().GetId();
        var account = new SirloinAccount(Guid.NewGuid())
        {
            Name = "test", EmailAddress = "test@example.test", CreationTime = DateTime.UtcNow
        };
        var own = CreateArrangement(userId, "own");
        own.SetStaffs([new Staff("ABC123456", "测试员工")]);
        own.OffItems.Add(new OffItem(Guid.NewGuid()) { ArrangementId = own.Id, Name = "OFF" });
        db.Accounts.Add(account);
        db.Arrangements.AddRange(own, CreateArrangement(Guid.NewGuid(), "other"));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var loaded = await db.Arrangements.Include(a => a.OffItems).SingleAsync();
        loaded.Id.ShouldBe(own.Id);
        loaded.GetStaffs().ShouldHaveSingleItem().Name.ShouldBe("测试员工");
        loaded.OffItems.ShouldHaveSingleItem().Name.ShouldBe("OFF");
        loaded.StoreName = "修改后的门店";
        var loadedAccount = await db.Accounts.SingleAsync();
        loadedAccount.Enable();
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        (await db.Arrangements.SingleAsync()).StoreName.ShouldBe("修改后的门店");
        (await db.Accounts.SingleAsync()).Disabled.ShouldBeFalse();
        using (GetRequiredService<IDataFilter>().Disable<IIsSirloinUserResource>())
            (await db.Arrangements.CountAsync()).ShouldBe(2);
        await uow.CompleteAsync();
    }

    [Theory]
    [InlineData("测试员工")]
    [InlineData("测试员工\"A\\B")]
    public async Task SQLite_stores_Chinese_staff_names_in_raw_arrangement_json(string staffName)
    {
        var provider = GetRequiredService<IDbContextProvider<SirloinDbContext>>();
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin();
        var db = await provider.GetDbContextAsync();
        var userId = GetRequiredService<ICurrentUser>().GetId();
        var arrangement = CreateArrangement(userId, "staff-json");
        var staff = new Staff("ABC123456", staffName);
        arrangement.SetStaffs([staff]);
        db.Arrangements.Add(arrangement);
        await db.SaveChangesAsync();

        // ABP decodes Unicode escapes when loading an entity, so check the stored text directly.
        var storedJson = await db.Database.SqlQuery<string>($"""
            SELECT ExtraProperties AS Value FROM SirloinArrangements WHERE Id = {arrangement.Id}
            """).SingleAsync();
        storedJson.ShouldContain("测试员工");

        using var document = JsonDocument.Parse(storedJson);
        var staffListJson = document.RootElement.GetProperty("Staffs").GetString();
        var storedStaffs = JsonSerializer.Deserialize<Staff[]>(staffListJson!);
        storedStaffs!.ShouldHaveSingleItem().ShouldBe(staff);
        await uow.CompleteAsync();
    }

    [Fact]
    public async Task SQLite_loads_staff_names_from_legacy_escaped_arrangement_json()
    {
        var provider = GetRequiredService<IDbContextProvider<SirloinDbContext>>();
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin();
        var db = await provider.GetDbContextAsync();
        var userId = GetRequiredService<ICurrentUser>().GetId();
        var arrangement = CreateArrangement(userId, "legacy-staff-json");
        db.Arrangements.Add(arrangement);
        await db.SaveChangesAsync();

        // Use the previous ABP column format so the current encoder cannot affect the fixture.
        const string legacyJson = """
            {"Staffs":"[{\u0022Id\u0022:\u0022ABC123456\u0022,\u0022Name\u0022:\u0022\u6D4B\u8BD5\u5458\u5DE5\u0022}]"}
            """;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE SirloinArrangements SET ExtraProperties = {legacyJson} WHERE Id = {arrangement.Id}
            """);
        db.ChangeTracker.Clear();

        var loaded = await db.Arrangements.SingleAsync(a => a.Id == arrangement.Id);
        loaded.GetStaffs().ShouldHaveSingleItem().ShouldBe(new Staff("ABC123456", "测试员工"));
        await uow.CompleteAsync();
    }

    private static Arrangement CreateArrangement(Guid userId, string storeId) => new(Guid.NewGuid())
    {
        SirloinUserId = userId, StoreId = storeId, StoreName = "测试门店",
        Brand = "brand", CreationTime = DateTime.UtcNow
    };
}
