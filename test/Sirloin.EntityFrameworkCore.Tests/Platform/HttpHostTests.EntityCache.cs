using System;
using System.Data.Common;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Core;
using Sirloin.EntityFrameworkCore;
using Sirloin.Sessions;
using Sirloin.Users;
using Volo.Abp.Caching;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Caching;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Uow;
using Xunit;

namespace Sirloin.Platform;

public partial class HttpHostTests
{
    [Fact]
    public async Task Aggregate_queries_use_distinct_caches_and_skip_database_reads_on_a_hit()
    {
        var arrangement = await SeedCacheArrangementAsync();
        await using var scope = fixture.CreateScope();
        var provider = scope.ServiceProvider;
        await provider.GetRequiredService<IDistributedCache<EntityCacheItemWrapper<SirloinAccountCacheItem>, Guid>>()
            .RemoveAsync(fixture.AccountId);
        await provider.GetRequiredService<IDistributedCache<EntityCacheItemWrapper<SirloinUserCacheItem>, Guid>>()
            .RemoveAsync(fixture.UserId);
        await provider.GetRequiredService<IDistributedCache<EntityCacheItemWrapper<SirloinSessionCacheItem>, Guid>>()
            .RemoveAsync(fixture.SessionId);

        var wrapperTypes = new[]
        {
            typeof(EntityCacheItemWrapper<SirloinAccountCacheItem>), typeof(EntityCacheItemWrapper<SirloinUserCacheItem>),
            typeof(EntityCacheItemWrapper<SirloinSessionCacheItem>), typeof(EntityCacheItemWrapper<ArrangementCacheItem>)
        };
        wrapperTypes.Select(CacheNameAttribute.GetCacheName).Distinct().Count().ShouldBe(wrapperTypes.Length);

        var paths = new[]
        {
            "/user-api/my/account", "/user-api/my/user", "/user-api/my/session", $"/user-api/arrangements/{arrangement.Id}"
        };
        foreach (var path in paths)
        {
            var before = fixture.Reads.Count;
            using var cold = await SendUserAsync(HttpMethod.Get, path);
            cold.StatusCode.ShouldBe(HttpStatusCode.OK);
            var readsAfterMiss = fixture.Reads.Count;
            readsAfterMiss.ShouldBeGreaterThan(before, path);

            using var warm = await SendUserAsync(HttpMethod.Get, path);
            warm.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await warm.Content.ReadAsStringAsync()).ShouldBe(await cold.Content.ReadAsStringAsync());
            fixture.Reads.Count.ShouldBe(readsAfterMiss, path);
        }
    }

    [Fact]
    public async Task Aggregate_query_falls_back_to_the_repository_when_the_cache_backend_fails()
    {
        var path = $"/admin-api/accounts/{fixture.AccountId}";
        using var expected = await SendAdminAsync(HttpMethod.Get, path);
        expected.StatusCode.ShouldBe(HttpStatusCode.OK);

        var before = fixture.Reads.Count;
        fixture.Cache.Unavailable = true;
        try
        {
            using var response = await SendAdminAsync(HttpMethod.Get, path);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync()).ShouldBe(await expected.Content.ReadAsStringAsync());
            fixture.Reads.Count.ShouldBeGreaterThan(before);
        }
        finally
        {
            fixture.Cache.Unavailable = false;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Transactional_account_read_sees_saved_changes_without_publishing_them(bool warmCache)
    {
        var path = $"/admin-api/accounts/{fixture.AccountId}";
        await using var scope = fixture.CreateScope();
        var services = scope.ServiceProvider;
        var cache = services.GetRequiredService<IDistributedCache<EntityCacheItemWrapper<SirloinAccountCacheItem>, Guid>>();
        await cache.RemoveAsync(fixture.AccountId);
        if (warmCache)
        {
            using var initial = await SendAdminAsync(HttpMethod.Get, path);
            initial.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await cache.GetAsync(fixture.AccountId)).ShouldNotBeNull().Value.ShouldNotBeNull().Disabled.ShouldBeFalse();
        }

        using (var uow = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true))
        {
            var accountService = services.GetRequiredService<IAccountAppService>();
            var userService = services.GetRequiredService<IUserAppService>();
            await accountService.DisableAsync(fixture.AccountId);
            await uow.SaveChangesAsync();

            var pending = await accountService.GetAsync(fixture.AccountId);
            var pendingUser = await userService.GetAdminDetailAsync(fixture.UserId);
            var shared = await cache.GetAsync(fixture.AccountId);
            await uow.RollbackAsync();

            pending.Disabled.ShouldBeTrue();
            pendingUser.Account.ShouldNotBeNull().Disabled.ShouldBeTrue();
            if (warmCache)
            {
                shared.ShouldNotBeNull().Value.ShouldNotBeNull().Disabled.ShouldBeFalse();
            }
            else
            {
                shared.ShouldBeNull();
            }
        }

        using var afterRollback = await SendAdminAsync(HttpMethod.Get, path);
        afterRollback.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await afterRollback.Content.ReadFromJsonAsync<AccountDto>()).ShouldNotBeNull().Disabled.ShouldBeFalse();
    }

    [Fact]
    public async Task Committed_user_changes_refresh_cached_profile()
    {
        const string path = "/user-api/my/user";
        using var original = await SendUserAsync(HttpMethod.Get, path);
        original.StatusCode.ShouldBe(HttpStatusCode.OK);
        var displayName = (await original.Content.ReadFromJsonAsync<UserDto>()).ShouldNotBeNull().DisplayName;

        async Task SetDisplayNameAsync(string name) => await WithDatabaseAsync(async db =>
        {
            var user = await db.Users.SingleAsync(item => item.Id == fixture.UserId);
            user.DisplayName = name;
        });

        await SetDisplayNameAsync("更新昵称");
        try
        {
            using var refreshed = await SendUserAsync(HttpMethod.Get, path);
            refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await refreshed.Content.ReadFromJsonAsync<UserDto>()).ShouldNotBeNull().DisplayName.ShouldBe("更新昵称");
        }
        finally
        {
            await SetDisplayNameAsync(displayName);
        }
    }

    [Fact]
    public async Task Arrangement_cache_preserves_ownership_on_misses_and_hits()
    {
        var arrangement = await SeedCacheArrangementAsync();
        var path = $"/user-api/arrangements/{arrangement.Id}";
        var otherUser = fixture.CreateToken(userId: fixture.ManagedUserId, accountId: fixture.ManagedAccountId);

        using var cold = await SendUserAsync(HttpMethod.Get, path, otherUser);
        cold.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadArrangementAsync(path)).Staffs.ShouldHaveSingleItem().Name.ShouldBe("测试员工");

        var before = fixture.Reads.Count;
        using var warm = await SendUserAsync(HttpMethod.Get, path, otherUser);
        warm.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        fixture.Reads.Count.ShouldBe(before);
        (await ReadArrangementAsync(path)).SirloinUserId.ShouldBe(fixture.UserId);
    }

    [Fact]
    public async Task Arrangement_cache_is_invalidated_by_api_updates_and_deletes()
    {
        var arrangement = await SeedCacheArrangementAsync();
        var path = $"/user-api/arrangements/{arrangement.Id}";
        (await ReadArrangementAsync(path)).OffItems.ShouldHaveSingleItem().Name.ShouldBe("休");

        using var update = await SendUserAsync(HttpMethod.Put, path, content: JsonContent.Create(new UpdateArrangementRequest
        {
            MapItems = [], OffItems = [new CreateOffItemDto { Name = "病假" }]
        }));
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadArrangementAsync(path)).OffItems.Select(item => item.Name).ShouldContain("病假");

        using var deleted = await SendUserAsync(HttpMethod.Delete, path);
        deleted.EnsureSuccessStatusCode();
        using var missing = await SendUserAsync(HttpMethod.Get, path);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Committed_changes_to_arrangement_children_and_staff_refresh_the_cached_detail()
    {
        var arrangement = await SeedCacheArrangementAsync();
        var path = $"/user-api/arrangements/{arrangement.Id}";
        var original = await ReadArrangementAsync(path);
        var shiftId = original.BaseItems.ShouldHaveSingleItem().Id;
        var mapId = original.MapItems.ShouldHaveSingleItem().Id;
        var offId = original.OffItems.ShouldHaveSingleItem().Id;

        await WithDatabaseAsync(async db =>
        {
            var shift = await db.Set<BaseItem>().SingleAsync(item => item.Id == shiftId);
            shift.Name = "早班更新";
        });
        (await ReadArrangementAsync(path)).BaseItems.ShouldHaveSingleItem().Name.ShouldBe("早班更新");

        await WithDatabaseAsync(async db =>
        {
            var map = await db.Set<MapItem>().SingleAsync(item => item.Id == mapId);
            map.PostOt = 2;
        });
        var updatedMap = (await ReadArrangementAsync(path)).MapItems.ShouldHaveSingleItem();
        updatedMap.PostOt.ShouldBe(2);
        updatedMap.BaseItemId.ShouldBe(shiftId);

        await WithDatabaseAsync(async db =>
        {
            var off = await db.Set<OffItem>().SingleAsync(item => item.Id == offId);
            db.Remove(off);
        });
        (await ReadArrangementAsync(path)).OffItems.ShouldBeEmpty();

        await WithDatabaseAsync(async db =>
        {
            var stored = await db.Arrangements.SingleAsync(item => item.Id == arrangement.Id);
            stored.SetStaffs([new Staff("ABC123456", "更新员工")]);
        });
        (await ReadArrangementAsync(path)).Staffs.ShouldHaveSingleItem().Name.ShouldBe("更新员工");
    }

    [Fact]
    public async Task Arrangement_cache_does_not_expose_rolled_back_data()
    {
        var arrangement = await SeedCacheArrangementAsync();
        var path = $"/user-api/arrangements/{arrangement.Id}";
        (await ReadArrangementAsync(path)).StoreName.ShouldBe(arrangement.StoreName);

        await WithDatabaseAsync(async db =>
        {
            var tracked = await db.Arrangements.SingleAsync(item => item.Id == arrangement.Id);
            tracked.StoreName = "已回滚";
            await db.SaveChangesAsync();
        }, commit: false);

        (await ReadArrangementAsync(path)).StoreName.ShouldBe(arrangement.StoreName);
        await using var scope = fixture.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDistributedCache<EntityCacheItemWrapper<ArrangementCacheItem>, Guid>>()
            .RemoveAsync(arrangement.Id);
        (await ReadArrangementAsync(path)).StoreName.ShouldBe(arrangement.StoreName);
    }

    private async Task<ArrangementDto> ReadArrangementAsync(string path)
    {
        using var response = await SendUserAsync(HttpMethod.Get, path);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ArrangementDto>()).ShouldNotBeNull();
    }

    private async Task<HttpResponseMessage> SendUserAsync(HttpMethod method, string path, string? token = null, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token ?? fixture.CreateToken());
        return await fixture.Client.SendAsync(request);
    }

    private async Task<Arrangement> SeedCacheArrangementAsync()
    {
        var id = Guid.NewGuid();
        var arrangement = new Arrangement(id)
        {
            SirloinUserId = fixture.UserId, StoreId = id.ToString("N"), StoreName = "测试门店",
            Brand = "brand", CreationTime = DateTime.UtcNow
        };
        var shift = new BaseItem(Guid.NewGuid())
        {
            ArrangementId = id, Name = "早班", From = "09:00", To = "18:00", ExternalId = "shift-1"
        };
        arrangement.BaseItems.Add(shift);
        arrangement.MapItems.Add(new MapItem(Guid.NewGuid())
        {
            ArrangementId = id, Name = "A", BaseItemId = shift.Id, BaseItem = shift
        });
        arrangement.OffItems.Add(new OffItem(Guid.NewGuid()) { ArrangementId = id, Name = "休" });
        arrangement.SetStaffs([new Staff("ABC123456", "测试员工")]);
        await WithDatabaseAsync(db =>
        {
            db.Arrangements.Add(arrangement);
            return Task.CompletedTask;
        });
        return arrangement;
    }

    private async Task WithDatabaseAsync(Func<SirloinDbContext, Task> action, bool commit = true)
    {
        await using var scope = fixture.CreateScope();
        var provider = scope.ServiceProvider;
        using var filter = provider.GetRequiredService<IDataFilter>().Disable<IIsSirloinUserResource>();
        using var uow = provider.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        var db = await provider.GetRequiredService<IDbContextProvider<SirloinDbContext>>().GetDbContextAsync();
        await action(db);
        if (commit)
        {
            await uow.CompleteAsync();
        }
        else
        {
            await uow.RollbackAsync();
        }
    }
}

public sealed class DatabaseReadCounter : DbCommandInterceptor
{
    public int Count { get; private set; }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Count++;
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}

public sealed class TestDistributedCache : IDistributedCache
{
    private readonly MemoryDistributedCache _memory = new(Options.Create(new MemoryDistributedCacheOptions()));

    public bool Unavailable { get; set; }

    private MemoryDistributedCache AvailableCache => Unavailable
        ? throw new InvalidOperationException("Distributed cache unavailable in this test.")
        : _memory;

    public byte[]? Get(string key) => AvailableCache.Get(key);
    public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => AvailableCache.GetAsync(key, token);
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => AvailableCache.Set(key, value, options);
    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) =>
        AvailableCache.SetAsync(key, value, options, token);
    public void Refresh(string key) => AvailableCache.Refresh(key);
    public Task RefreshAsync(string key, CancellationToken token = default) => AvailableCache.RefreshAsync(key, token);
    public void Remove(string key) => AvailableCache.Remove(key);
    public Task RemoveAsync(string key, CancellationToken token = default) => AvailableCache.RemoveAsync(key, token);
}
