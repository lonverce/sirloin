using System;
using System.Collections.Generic;
using System.Text.Json;
using Sirloin.Accounts;
using Sirloin.Arrangements;
using Sirloin.Sessions;
using Sirloin.Users;
using Shouldly;
using Volo.Abp.Caching;
using Volo.Abp.ObjectMapping;
using Xunit;

namespace Sirloin.Platform;

public class MappingAndJsonTests : SirloinApplicationTestBase<SirloinApplicationTestModule>
{
    private readonly IObjectMapper<SirloinApplicationModule> _mapper;

    public MappingAndJsonTests() => _mapper = GetRequiredService<IObjectMapper<SirloinApplicationModule>>();

    [Fact]
    public void Account_user_and_session_maps_preserve_fields_and_computed_role()
    {
        var now = DateTime.UtcNow;
        var account = new SirloinAccount(Guid.NewGuid())
        {
            Name = "tester", EmailAddress = "tester@example.test", CreationTime = now
        };
        account.Enable();
        var user = new SirloinUser(Guid.NewGuid(), "ABC123456")
        {
            SirloinAccountId = account.Id, DisplayName = "测试员工", CreationTime = now
        };
        var session = new SirloinSession(Guid.NewGuid(), SirloinSessionConst.UserRole)
        {
            SirloinAccountId = account.Id, CreationTime = now
        };
        session.UseEmailVerification("123456", account.EmailAddress, 10);

        var accountDto = _mapper.Map<SirloinAccount, AccountDto>(account);
        accountDto.Id.ShouldBe(account.Id);
        accountDto.Name.ShouldBe(account.Name);
        accountDto.EmailAddress.ShouldBe(account.EmailAddress);
        accountDto.Disabled.ShouldBeFalse();
        var userDto = _mapper.Map<SirloinUser, UserDto>(user);
        userDto.Id.ShouldBe(user.Id);
        userDto.SirloinAccountId.ShouldBe(account.Id);
        userDto.DisplayName.ShouldBe(user.DisplayName);
        userDto.StaffAccount.ShouldBe(user.StaffAccount);
        var sessionDto = _mapper.Map<SirloinSession, SessionDto>(session);
        sessionDto.Role.ShouldBe(SirloinSessionConst.UserRole);
        sessionDto.SirloinAccountId.ShouldBe(account.Id);
        sessionDto.Status.ShouldBe(session.Status);
        sessionDto.CreateType.ShouldBe(session.CreateType);
        sessionDto.CreationTime.ShouldBe(now);
        sessionDto.ExpirationTime.ShouldBe(session.ExpirationTime);
        var verifying = _mapper.Map<SirloinSession, VerifyingSessionDto>(session);
        verifying.Id.ShouldBe(session.Id);
        verifying.Status.ShouldBe(session.Status);
        verifying.ExpirationTime.ShouldBe(session.ExpirationTime);

        // Mapping onto an existing instance is also used by ABP's mapper contract.
        sessionDto.Role = "stale";
        _mapper.Map(session, sessionDto).Role.ShouldBe(SirloinSessionConst.UserRole);

        AssertCacheRoundTrip<SirloinAccount, SirloinAccountCacheItem, AccountDto>(account);
        AssertCacheRoundTrip<SirloinUser, SirloinUserCacheItem, UserDto>(user);
        AssertCacheRoundTrip<SirloinSession, SirloinSessionCacheItem, SessionDto>(session);
    }

    [Fact]
    public void Arrangement_maps_preserve_nested_items_and_staffs_stored_in_extra_properties()
    {
        var arrangement = new Arrangement(Guid.NewGuid())
        {
            SirloinUserId = Guid.NewGuid(), StoreId = "store-1", StoreName = "测试门店",
            Brand = "brand", CreationTime = DateTime.UtcNow, Disabled = true
        };
        var baseItem = new BaseItem(Guid.NewGuid())
        {
            ArrangementId = arrangement.Id, Name = "早班", From = "09:00", To = "18:00",
            ExternalId = "shift-1", IsShared = true
        };
        arrangement.BaseItems.Add(baseItem);
        arrangement.MapItems.Add(new MapItem(Guid.NewGuid())
        {
            ArrangementId = arrangement.Id, Name = "A", BaseItemId = baseItem.Id,
            BaseItem = baseItem, PreOt = 1.5f, PostOt = 0.5f, SupportAutoAdd = true
        });
        arrangement.OffItems.Add(new OffItem(Guid.NewGuid()) { ArrangementId = arrangement.Id, Name = "OFF" });
        arrangement.SetStaffs([new Staff("ABC123456", "测试员工")]);

        var dto = _mapper.Map<Arrangement, ArrangementDto>(arrangement);
        dto.Id.ShouldBe(arrangement.Id);
        dto.StoreId.ShouldBe(arrangement.StoreId);
        dto.SirloinUserId.ShouldBe(arrangement.SirloinUserId);
        dto.BaseItems.ShouldHaveSingleItem().ExternalId.ShouldBe("shift-1");
        dto.MapItems.ShouldHaveSingleItem().PreOt.ShouldBe(1.5f);
        dto.MapItems[0].BaseItemId.ShouldBe(baseItem.Id);
        dto.MapItems[0].SupportAutoAdd.ShouldBeTrue();
        dto.OffItems.ShouldHaveSingleItem().Name.ShouldBe("OFF");
        dto.Staffs.ShouldHaveSingleItem().Id.ShouldBe("ABC123456");
        var listed = _mapper.Map<List<Arrangement>, List<ArrangementListDto>>([arrangement]);
        listed.ShouldHaveSingleItem().Disabled.ShouldBeTrue();
        listed[0].Staffs.ShouldHaveSingleItem().Name.ShouldBe("测试员工");

        AssertCacheRoundTrip<Arrangement, ArrangementCacheItem, ArrangementDto>(arrangement);
    }

    private void AssertCacheRoundTrip<TEntity, TCacheItem, TDto>(TEntity entity) where TCacheItem : class
    {
        var serializer = GetRequiredService<IDistributedCacheSerializer>();
        var cacheItem = _mapper.Map<TEntity, TCacheItem>(entity);
        var bytes = serializer.Serialize(cacheItem);
        using var cacheJson = JsonDocument.Parse(bytes);
        foreach (var property in cacheJson.RootElement.EnumerateObject())
        {
            property.Name.ShouldNotBeOneOf("passwordMd5", "verifyCode", "token", "extraProperties");
        }

        var restored = serializer.Deserialize<TCacheItem>(bytes);
        var fromCache = _mapper.Map<TCacheItem, TDto>(restored);
        var fromEntity = _mapper.Map<TEntity, TDto>(entity);
        JsonSerializer.Serialize(fromCache).ShouldBe(JsonSerializer.Serialize(fromEntity));
    }

    [Fact]
    public void Polymorphic_arrangement_updates_keep_type_discriminators_and_values()
    {
        var id = Guid.NewGuid();
        var request = new UpdateArrangementRequest
        {
            MapItems = [new CreateMapItemDto { Name = "A", BaseItemId = id, PreOt = 1.5f },
                new UpdateMapItemDto { Id = id, PostOt = 2 }, new DeleteMapItemDto { Id = id }],
            OffItems = [new CreateOffItemDto { Name = "OFF" }, new DeleteOffItemDto { Id = id, Name = "休" }]
        };
        var json = JsonSerializer.Serialize(request, JsonSerializerOptions.Web);
        json.ShouldContain("\"$type\":\"create\"");
        json.ShouldContain("\"$type\":\"update\"");
        json.ShouldContain("\"$type\":\"delete\"");
        var restored = JsonSerializer.Deserialize<UpdateArrangementRequest>(json, JsonSerializerOptions.Web)!;
        restored.MapItems[0].ShouldBeOfType<CreateMapItemDto>().PreOt.ShouldBe(1.5f);
        restored.MapItems[1].ShouldBeOfType<UpdateMapItemDto>().Id.ShouldBe(id);
        restored.MapItems[2].ShouldBeOfType<DeleteMapItemDto>().Id.ShouldBe(id);
        restored.OffItems[0].ShouldBeOfType<CreateOffItemDto>().Name.ShouldBe("OFF");
        restored.OffItems[1].ShouldBeOfType<DeleteOffItemDto>().Id.ShouldBe(id);
    }

    [Fact]
    public void Verification_result_keeps_the_existing_string_discriminator()
    {
        SessionVerifyResult result = new SessionVerifyFailedResult { AllowRetryCount = 2, ExpiresAt = DateTime.UtcNow };
        var json = JsonSerializer.Serialize(result, JsonSerializerOptions.Web);
        json.ShouldContain("\"success\":\"false\"");
        JsonSerializer.Deserialize<SessionVerifyResult>(json, JsonSerializerOptions.Web)
            .ShouldBeOfType<SessionVerifyFailedResult>().AllowRetryCount.ShouldBe(2);
    }
}
