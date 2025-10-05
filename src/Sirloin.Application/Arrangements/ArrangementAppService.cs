using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Sirloin.Loreals;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace Sirloin.Arrangements;

[UsedImplicitly]
public class ArrangementAppService(IArrangementRepository repository) : SirloinAppService, IArrangementAppService
{
    public async Task<PagedResultDto<ArrangementListDto>> GetPageAsync(SearchArrangementListRequest request,
        CancellationToken cancellationToken = default)
    {
        var q = await repository.GetQueryableAsync();

        var total = await AsyncExecuter.LongCountAsync(q, cancellationToken);
        q = q.Skip(request.SkipCount).Take(request.MaxResultCount);
        var items = await AsyncExecuter.ToListAsync(q, cancellationToken);
        var itemsDto = ObjectMapper.Map<List<Arrangement>, List<ArrangementListDto>>(items);

        return new PagedResultDto<ArrangementListDto>(total, itemsDto);
    }

    public async Task<ArrangementDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var arrangement = await repository.GetAsync(id, true, cancellationToken);
        return ObjectMapper.Map<Arrangement, ArrangementDto>(arrangement);
    }

    public async Task ReloadAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetId();
        var user = await UserRepository.GetAsync(userId, true, cancellationToken);
        var staffAccount = user.StaffAccount;

        var now = Clock.Now;

        await foreach (var (store, preArrangement) in LorealHelper.GetBasicAsync(staffAccount, now, cancellationToken))
        {
            var arrangement = await repository.FindAsync(x => x.SirloinUserId == userId && x.StoreId == store.Id && x.Brand == store.Brand,
                true, cancellationToken);

            if (arrangement is null)
            {
                await CreateAsync(staffAccount, store, preArrangement, cancellationToken);    
            }
            else
            {
                await UpdateAsync(arrangement, store, preArrangement, cancellationToken);
            }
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
            
                        if (createMapItemDto.PostOt != null || createMapItemDto.PreOt != null)
                        {
                            throw new BusinessException(SirloinErrorCodes.AutoAddItemSetOt)
                                .WithData("Name", createMapItemDto.Name);
                        }
                    }
                    
                    arrangement.MapItems.Add(new MapItem(GuidGenerator.Create())
                    {
                        Name = createMapItemDto.Name,
                        ArrangementId = arrangement.Id,
                        BaseItemId = createMapItemDto.BaseItemId,
                        BaseItem = baseItem,
                        IsAutoAddByPost = createMapItemDto.IsAutoAddByPost,
                        SupportAutoAdd = createMapItemDto.SupportAutoAdd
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
            
                        if (updateMapItemDto.PostOt != null || updateMapItemDto.PreOt != null)
                        {
                            throw new BusinessException(SirloinErrorCodes.AutoAddItemSetOt)
                                .WithData("Name", mapItem.Name);
                        }
                    }
                    
                    mapItem.IsAutoAddByPost = updateMapItemDto.IsAutoAddByPost;
                    mapItem.SupportAutoAdd = updateMapItemDto.SupportAutoAdd;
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

    private async Task CreateAsync(string staffAccount, LorealStoreDto store, PreArrangementResponse preArrangement,
        CancellationToken cancellationToken = default)
    {
        var workShiftItems = preArrangement.WorkShift;
        var userId = CurrentUser.GetId();

        // 创建Arrangement
        var arrangement = new Arrangement(GuidGenerator.Create())
        {
            SirloinUserId = userId,
            StaffAccount = staffAccount,
            StaffName = preArrangement.StaffArrangements.First(dto => dto.StaffId == staffAccount).StaffName,
            StoreId = store.Id,
            StoreName = store.Name,
            Brand = store.Brand,
            CreationTime = Clock.Now,
        };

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

        await repository.InsertAsync(arrangement, false, cancellationToken);
    }

    private async Task UpdateAsync(Arrangement description, 
        LorealStoreDto store, PreArrangementResponse preArrangement, CancellationToken token = default)
    {
        description.StoreName = store.Name;
        
        var existedBaseItemDic = description.BaseItems
            .Where(item => !string.IsNullOrEmpty(item.ExternalId))
            .ToDictionary(item => item.ExternalId!);
        
        foreach (var requestBaseItem in preArrangement.WorkShift)
        {
            if (!existedBaseItemDic.TryGetValue(requestBaseItem.Id, out var baseItem))
            {
                baseItem = new BaseItem(GuidGenerator.Create())
                {
                    ArrangementId = description.Id,
                    Name = requestBaseItem.Name,
                    From = requestBaseItem.StartTime,
                    To = requestBaseItem.EndTime,
                    ExternalId = requestBaseItem.Id,
                    IsShared = requestBaseItem.Share == "1"
                };
                
                description.BaseItems.Add(baseItem);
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
        description.BaseItems.RemoveAll(baseItem => deletingBaseItems.Contains(baseItem.Id));
        description.MapItems.RemoveAll(mapItem => deletingBaseItems.Contains(mapItem.BaseItemId));
        
        await repository.UpdateAsync(description, false, token);
    }
}