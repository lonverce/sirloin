namespace Sirloin.Arrangements;

[UsedImplicitly]
public class ArrangementAppService(
    IArrangementRepository repository,
    IEntityCache<ArrangementCacheItem, Guid> arrangementCache,
    IUserAppService userAppService) : SirloinAppService, IArrangementAppService
{
    private LorealClient LorealClient => LazyServiceProvider.LazyGetRequiredService<LorealClient>();

    public async Task<List<ArrangementListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var q = await repository.GetQueryableAsync();
        q = q.OrderByDescending(x => x.CreationTime);

        var items = await AsyncExecuter.ToListAsync(q, cancellationToken);
        return ObjectMapper.Map<List<Arrangement>, List<ArrangementListDto>>(items);
    }

    public async Task<ArrangementDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (HasTransactionalUnitOfWork)
        {
            var storedArrangement = await repository.GetAsync(id, cancellationToken: cancellationToken);
            return ObjectMapper.Map<Arrangement, ArrangementDto>(storedArrangement);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var arrangement = await arrangementCache.GetAsync(id);

        // 按 ID 共享的缓存命中时不会执行 EF 查询过滤器。返回数据前使用同样的用户归属规则。
        if (DataFilter.IsEnabled<IIsSirloinUserResource>() && arrangement.SirloinUserId != (CurrentUser.Id ?? Guid.Empty))
        {
            throw new EntityNotFoundException<Arrangement>(id);
        }

        return ObjectMapper.Map<ArrangementCacheItem, ArrangementDto>(arrangement);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var arrangement = await repository.FindAsync(id, true, cancellationToken);
        if (arrangement is null)
        {
            return;
        }
        
        await repository.DeleteAsync(arrangement, false, cancellationToken);
    }

    public async Task ReloadAsync(CancellationToken cancellationToken)
    {
        if (!DataFilter.IsEnabled<IIsSirloinUserResource>())
        {
            throw new InvalidOperationException("IIsSirloinUserResource is not enabled");
        }
        
        var userId = CurrentUser.GetId();
        var user = await userAppService.GetAsync(userId, cancellationToken);
        var staffAccount = user.StaffAccount;
        using var logScope = Logger.BeginScope(new Dictionary<string, object>()
        {
            ["UserId"] = user.Id,
            ["StaffAccount"] = staffAccount,
        });
        
        var now = Clock.Now;
        Logger.LogInformation("正在拉取员工门店配置");
        var allArrangements = await AsyncExecuter.ToListAsync(await repository.WithDetailsAsync(), cancellationToken);
        var arrangementByStoreId = allArrangements
            .ToDictionary(a => a.StoreId, a => a);
        
        var currentStores = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        
        await foreach (var (store, allStaffs, preArrangement) in LorealClient.GetBasicAsync(staffAccount, now, cancellationToken))
        {
            using var innerScope = Logger.BeginScope(new Dictionary<string, object>()
            {
                ["StoreId"] = store.Id,
                ["StoreName"] = store.Name,
                ["Brand"] = store.Brand,
            });
            
            var staffName = allStaffs
                .Where(staff => staff.Id == staffAccount)
                .Select(staff => staff.Name)
                .FirstOrDefault(user.DisplayName);
            
            if (!arrangementByStoreId.TryGetValue(store.Id, out var arrangement))
            {
                Logger.LogInformation("{StaffName}正在创建门店配置({Brand}-{StoreName})", staffName, store.Brand, store.Name);
                arrangement = await InternalCreateAsync(store, allStaffs, preArrangement, cancellationToken);
                arrangementByStoreId[store.Id] = arrangement;
            }
            else
            {
                Logger.LogInformation("{StaffName}正在更新配置({Brand}-{StoreName})", staffName, store.Brand, store.Name);
                await InternalUpdateAsync(arrangement, store, allStaffs, preArrangement, cancellationToken);
            }
            
            currentStores.Add(store.Id);
        }

        var disabledArrangements = allArrangements.Where(a => !currentStores.Contains(a.StoreId)).ToList();
        if (disabledArrangements.Count > 0)
        {
            foreach (var arrangement in disabledArrangements)
            {
                arrangement.Disabled = true;
                Logger.LogInformation("{StaffName}正在禁用配置({Brand}-{StoreName})", user.DisplayName,
                    arrangement.Brand, arrangement.StoreName);
            }
            
            await repository.UpdateManyAsync(disabledArrangements, true, cancellationToken);
        }
    }

    public async Task<ArrangementDto> UpdateAsync(Guid id, UpdateArrangementRequest request, CancellationToken cancellationToken = default)
    {
        var arrangement = await repository.GetAsync(id, true, cancellationToken);

        foreach (var upsertMapItemDto in request.MapItems)
        {
            switch (upsertMapItemDto)
            {
                case CreateMapItemDto createMapItemDto:
                {
                    var baseItem = arrangement.BaseItems.FirstOrDefault(b => b.Id == createMapItemDto.BaseItemId);
                    if (baseItem is null)
                    {
                        throw new BusinessException(SirloinErrorCodes.BaseItemNotFound)
                            .WithData("Name", createMapItemDto.Name);
                    }
                    var hasSameNameItem = arrangement.MapItems.Any(b => b.Name == createMapItemDto.Name);
                    if (hasSameNameItem)
                    {
                        throw new BusinessException(SirloinErrorCodes.MapItemNameConflict)
                            .WithData("Name", createMapItemDto.Name);
                    }

                    if (createMapItemDto.SupportAutoAdd)
                    {
                        if (createMapItemDto.Name.Contains("+"))
                        {
                            throw new BusinessException(SirloinErrorCodes.AutoAddItemNameContainsAdd)
                                .WithData("Name", createMapItemDto.Name);
                        }

                        createMapItemDto.PostOt = createMapItemDto.PreOt = null;
                    }
                    
                    arrangement.MapItems.Add(new MapItem(GuidGenerator.Create())
                    {
                        Name = createMapItemDto.Name,
                        ArrangementId = arrangement.Id,
                        BaseItemId = createMapItemDto.BaseItemId,
                        BaseItem = baseItem,
                        IsAutoAddByPost = createMapItemDto.IsAutoAddByPost,
                        SupportAutoAdd = createMapItemDto.SupportAutoAdd,
                        PostOt = createMapItemDto.PostOt,
                        PreOt = createMapItemDto.PreOt,
                    });
                    break;
                }
                case UpdateMapItemDto updateMapItemDto:
                {
                    var mapItem = arrangement.MapItems.FirstOrDefault(b => b.Id == updateMapItemDto.Id);
                    if (mapItem is null)
                    {
                        throw new BusinessException(SirloinErrorCodes.MapItemNotFound);
                    }

                    if (mapItem.BaseItemId != updateMapItemDto.BaseItemId)
                    {
                        var baseItem = arrangement.BaseItems.FirstOrDefault(b => b.Id == updateMapItemDto.BaseItemId);
                        if (baseItem is null)
                        {
                            throw new BusinessException(SirloinErrorCodes.BaseItemNotFound)
                                .WithData("Name", mapItem.Name);
                        }
                        
                        mapItem.BaseItem = baseItem;
                        mapItem.BaseItemId = baseItem.Id;
                    }
                    
                    if (updateMapItemDto.SupportAutoAdd)
                    {
                        if (mapItem.Name.Contains("+"))
                        {
                            throw new BusinessException(SirloinErrorCodes.AutoAddItemNameContainsAdd)
                                .WithData("Name", mapItem.Name);
                        }

                        mapItem.SupportAutoAdd = true;
                        mapItem.IsAutoAddByPost = updateMapItemDto.IsAutoAddByPost;
                        mapItem.PostOt = mapItem.PreOt = null;
                    }
                    else
                    {
                        mapItem.SupportAutoAdd = false;
                        mapItem.IsAutoAddByPost = false;
                        mapItem.PostOt = updateMapItemDto.PostOt;
                        mapItem.PreOt = updateMapItemDto.PreOt;
                    }
                    
                    break;
                }
                case DeleteMapItemDto deleteMapItemDto:
                {
                    arrangement.MapItems.RemoveAll(item => item.Id == deleteMapItemDto.Id);
                    break;
                }
                default:
                    throw new AbpValidationException();
            }
        }

        foreach (var upsertOffItemDto in request.OffItems)
        {
            switch (upsertOffItemDto)
            {
                case CreateOffItemDto createOffItemDto:
                {
                    var hasSameItem = arrangement.OffItems.Any(b => b.Name == createOffItemDto.Name);
                    if (hasSameItem)
                    {
                        throw new BusinessException(SirloinErrorCodes.OffItemNameConflict)
                            .WithData("Name", createOffItemDto.Name);
                    }
                    arrangement.OffItems.Add(new OffItem(GuidGenerator.Create())
                    {
                        ArrangementId = arrangement.Id,
                        Name = createOffItemDto.Name,
                    });
                    break;
                }
                case DeleteOffItemDto deleteOffItemDto:
                {
                    arrangement.OffItems.RemoveAll(item => item.Id == deleteOffItemDto.Id);
                    break;
                }
                default:
                    throw new AbpValidationException();
            }
        }
        
        await repository.UpdateAsync(arrangement, false, cancellationToken);
        return ObjectMapper.Map<Arrangement, ArrangementDto>(arrangement);
    }

    private async Task<Arrangement> InternalCreateAsync(LorealStoreDto store, LorealEmployeeDto[] staffs, PreArrangementResponse preArrangement,
        CancellationToken cancellationToken = default)
    {
        var workShiftItems = preArrangement.WorkShift;
        var userId = CurrentUser.GetId();

        // 创建Arrangement
        var arrangement = new Arrangement(GuidGenerator.Create())
        {
            SirloinUserId = userId,
            StoreId = store.Id,
            StoreName = store.Name,
            Brand = store.Brand,
            CreationTime = Clock.Now,
        };

        arrangement.SetStaffs(staffs
            .DistinctBy(sa => sa.Id)
            .OrderBy(sa => sa.Id)
            .Select(sa => new Staff(sa.Id, sa.Name))
            .ToList());

        // 创建BaseItems
        foreach (var item in workShiftItems)
        {
            var baseItem = new BaseItem(GuidGenerator.Create())
            {
                ArrangementId = arrangement.Id,
                Name = item.Name,
                From = item.StartTime,
                To = item.EndTime,
                IsShared = item.Share == "1",
                ExternalId = item.Id
            };
            arrangement.BaseItems.Add(baseItem);
        }

        // 创建OffItems
        string[] predefineOffItemNames = ["OFF", "休假", "病假", "婚假", "丧假", "产假", "年假"];

        foreach (var offItemName in predefineOffItemNames)
        {
            arrangement.OffItems.Add(new OffItem(GuidGenerator.Create())
            {
                ArrangementId = arrangement.Id,
                Name = offItemName,
            });
        }

        // 创建MapItems
        foreach (var baseItem in arrangement.BaseItems.Where(item => item is { IsShared: true, Name.Length: 2 }))
        {
            var mapItem = new MapItem(GuidGenerator.Create())
            {
                ArrangementId = arrangement.Id,
                Name = baseItem.Name,
                BaseItemId = baseItem.Id,
                BaseItem = baseItem,
            };

            arrangement.MapItems.Add(mapItem);
        }

        return await repository.InsertAsync(arrangement, true, cancellationToken);
    }

    private async Task InternalUpdateAsync(Arrangement arrangement, 
        LorealStoreDto store, LorealEmployeeDto[] staffs, PreArrangementResponse preArrangement, CancellationToken token = default)
    {
        arrangement.StoreName = store.Name;
        
        arrangement.SetStaffs([.. staffs
            .DistinctBy(sa => sa.Id)
            .OrderBy(sa => sa.Id)
            .Select(sa => new Staff(sa.Id, sa.Name))]);
        
        var existedBaseItemDic = arrangement.BaseItems
            .ToDictionary(item => item.ExternalId);
        
        foreach (var requestBaseItem in preArrangement.WorkShift)
        {
            if (!existedBaseItemDic.TryGetValue(requestBaseItem.Id, out var baseItem))
            {
                baseItem = new BaseItem(GuidGenerator.Create())
                {
                    ArrangementId = arrangement.Id,
                    Name = requestBaseItem.Name,
                    From = requestBaseItem.StartTime,
                    To = requestBaseItem.EndTime,
                    ExternalId = requestBaseItem.Id,
                    IsShared = requestBaseItem.Share == "1"
                };
                
                arrangement.BaseItems.Add(baseItem);
            }
            else
            {
                baseItem.Name = requestBaseItem.Name;
                baseItem.From = requestBaseItem.StartTime;
                baseItem.To = requestBaseItem.EndTime;
                baseItem.IsShared = requestBaseItem.Share == "1";
                
                existedBaseItemDic.Remove(requestBaseItem.Id);
            }
        }
        
        var deletingBaseItems = existedBaseItemDic.Values.Select(item => item.Id).ToHashSet();
        arrangement.BaseItems.RemoveAll(baseItem => deletingBaseItems.Contains(baseItem.Id));
        arrangement.MapItems.RemoveAll(mapItem => deletingBaseItems.Contains(mapItem.BaseItemId));
        arrangement.Disabled = false;
        await repository.UpdateAsync(arrangement, true, token);
    }
}
