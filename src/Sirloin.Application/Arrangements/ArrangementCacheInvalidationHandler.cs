using Volo.Abp.Caching;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.Uow;

namespace Sirloin.Arrangements;

/// <summary>
/// 排班子项可以单独提交变更，EF Core 此时未必发布排班聚合根的变更事件。
/// </summary>
public sealed class ArrangementCacheInvalidationHandler(
    IDistributedCache<EntityCacheItemWrapper<ArrangementCacheItem>, Guid> cache,
    IUnitOfWorkManager unitOfWorkManager)
    : ILocalEventHandler<EntityChangedEventData<BaseItem>>,
      ILocalEventHandler<EntityChangedEventData<MapItem>>,
      ILocalEventHandler<EntityChangedEventData<OffItem>>,
      ITransientDependency
{
    public Task HandleEventAsync(EntityChangedEventData<BaseItem> eventData) => InvalidateAsync(eventData.Entity.ArrangementId);

    public Task HandleEventAsync(EntityChangedEventData<MapItem> eventData) => InvalidateAsync(eventData.Entity.ArrangementId);

    public Task HandleEventAsync(EntityChangedEventData<OffItem> eventData) => InvalidateAsync(eventData.Entity.ArrangementId);

    private async Task InvalidateAsync(Guid arrangementId)
    {
        // 与 ABP 排班 Entity Cache 使用同一个缓存包装类型和聚合根 ID。
        await cache.RemoveAsync(arrangementId);

        // 提交后再清理一次，避免其他请求在提交前用旧的数据库数据回填缓存。
        if (unitOfWorkManager.Current is not null)
        {
            await cache.RemoveAsync(arrangementId, considerUow: true);
        }
    }
}
