using Application.DTOs;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq;
namespace Application.Services
{
    public class ForceListService : GenericService<ForceList, ForceListReadDto, ForceListCreateDto, ForceListUpdateDto>, IForceListService
    {
        private readonly IUnitService _unitService;
        private readonly IForceListRepository _forceListRepository;
        private readonly IMapper _mapper;
        private readonly IAssetService _assetService;
        public ForceListService(
            IForceListRepository forceListRepository,
            IUnitService unitService,
            IAssetService assetService,
            IMapper mapper
        ) : base(forceListRepository, mapper)
        {
            _forceListRepository = forceListRepository;
            _unitService = unitService;
            _assetService = assetService;
            _mapper = mapper;
        }

        public async Task<IEnumerable<ForceListReadDto>> GetAllAsync(Guid userId)
        {
            var lists = await _forceListRepository.GetAllWithUnitsAsync(userId);
            return _mapper.Map<IEnumerable<ForceListReadDto>>(lists);
        }

        public async Task<IEnumerable<ForceListDeletedReadDto>> GetAllDeletedAsync()
        {
            var lists = await _forceListRepository.GetAllDeletedAsync();
            return _mapper.Map<IEnumerable<ForceListDeletedReadDto>>(lists);
        }

        public async Task<ForceListReadDto> GetByIdAsync(Guid id)
        {
            ForceList? forceList = await _forceListRepository.GetByIdWithUnitsAsync(id);
            return _mapper.Map<ForceListReadDto>(forceList);
        }
        public Task<List<string>> GetAvailableFactionsAsync(bool includeTesting = false)
            => _unitService.GetAvailableFactionsAsync(includeTesting);

        public Task<List<Unit>> GetUnitsForFactionAsync(string faction, bool includeTesting = false)
            => _unitService.GetUnitsByFactionAsync(faction, includeTesting);

        public async Task<List<AssetReadDTO>> GetAssetsForFactionAsync(string faction, bool includeTesting = false)
        {
            IEnumerable<AssetReadDTO> assets = await _assetService.GetAllByFactionAsync(faction, includeTesting);
            return assets?.ToList() ?? new List<AssetReadDTO>();
        }
        public async Task<Guid> CreateForceListAsync(ForceListCreateDto dto)
        {
            ForceList forceList = _mapper.Map<ForceList>(dto);
            forceList.Allegiance = await _forceListRepository.GetAllegianceAsync(forceList.Allegiance.Type);

            await _forceListRepository.AddAsync(forceList);
            return forceList.Id;
        }

        public async Task<ForceListSyncResultDto> SyncAsync(ForceListSyncDto dto, Guid userId, bool includeTesting = false)
        {
            if (dto.Id == Guid.Empty || dto.MutationId == Guid.Empty)
                throw new ArgumentException("List ID and mutation ID are required.");
            if (dto.ExpectedRevision < 0 || dto.MaxDp is < 1 or > sbyte.MaxValue)
                throw new ArgumentException("List revision or maximum DP is invalid.");
            if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Faction))
                throw new ArgumentException("List name and faction are required.");
            if (dto.UnitIds is null || dto.AssetIds is null)
                throw new ArgumentException("Unit and asset selections are required.");

            ForceList? forceList = await _forceListRepository.GetForSyncAsync(dto.Id);
            if (forceList?.DeletedAt is not null)
                throw new ForceListSyncConflictException("This force list has been deleted.");

            if (forceList is not null)
            {
                if (forceList.UserId != userId)
                    throw new UnauthorizedAccessException();
                if (forceList.LastMutationId == dto.MutationId)
                    return new ForceListSyncResultDto(forceList.Id, forceList.Revision, dto.MutationId);
                if (forceList.Revision != dto.ExpectedRevision)
                    throw new ForceListSyncConflictException("The force list changed on another device.");
            }
            else if (dto.ExpectedRevision != 0)
            {
                throw new ForceListSyncConflictException("The force list does not exist on the server.");
            }

            List<Unit> units = new(dto.UnitIds.Count);
            foreach (Guid unitId in dto.UnitIds)
            {
                Unit unit = await _unitService.GetUnitTrackedAsync(unitId);
                if (unit.Status != 0 && !(includeTesting && unit.Status == 1))
                    throw new ForceListSyncConflictException("A selected unit is not available to this account.");
                units.Add(unit);
            }

            List<Asset> assets = new(dto.AssetIds.Count);
            foreach (Guid assetId in dto.AssetIds)
            {
                Asset? asset = await _assetService.GetEntityByIdAsync(assetId);
                if (asset is null || (asset.Status != 0 && !(includeTesting && asset.Status == 1)))
                    throw new ForceListSyncConflictException("A selected asset is no longer available.");
                assets.Add(asset);
            }

            bool isNew = forceList is null;
            forceList ??= new ForceList
            {
                Id = dto.Id,
                UserId = userId,
                Revision = 0
            };

            forceList.Name = dto.Name.Trim();
            forceList.Faction = dto.Faction;
            forceList.MaxDp = (sbyte)dto.MaxDp;
            forceList.Allegiance = await _forceListRepository.GetAllegianceAsync(dto.Allegiance);
            forceList.ForceListUnits.Clear();
            forceList.ForceListAssets.Clear();

            foreach (Unit unit in units)
                forceList.ForceListUnits.Add(new ForceListUnit { ForceList = forceList, Unit = unit, UnitId = unit.Id });
            foreach (Asset asset in assets)
                forceList.ForceListAssets.Add(new ForceListAsset { ForceList = forceList, Asset = asset, AssetId = asset.Id });

            forceList.CurrentDp = units.Sum(unit => (int)unit.DPCost) + assets.Sum(asset => (int)asset.DpCost);
            forceList.CurrentSp = (sbyte)units.Where(unit => unit.SPCost < 0).Sum(unit => Math.Abs((int)unit.SPCost));
            forceList.MaxSp = (sbyte)units.Where(unit => unit.SPCost > 0).Sum(unit => (int)unit.SPCost);
            forceList.LastMutationId = dto.MutationId;
            forceList.Revision++;
            forceList.UpdatedAt = DateTime.UtcNow;

            if (isNew)
                await _forceListRepository.AddAsync(forceList);
            else
                await _forceListRepository.SaveAsync();

            return new ForceListSyncResultDto(forceList.Id, forceList.Revision, dto.MutationId);
        }

        public Task<Guid?> GetOwnerIdAsync(Guid forceListId)
            => _forceListRepository.GetOwnerIdAsync(forceListId);
        private static (sbyte usedSp, sbyte maxSp) CalculateSp(IEnumerable<ForceListUnit> units)
        {
            int maxSp = units
                .Where(u => (u.Unit?.SPCost ?? 0) > 0)
                .Sum(u => u.Unit!.SPCost);

            int usedSp = units
                .Where(u => (u.Unit?.SPCost ?? 0) < 0)
                .Sum(u => Math.Abs(u.Unit!.SPCost));

            return ((sbyte)usedSp, (sbyte)maxSp);
        }
        private static int CalculateDp(ForceList forceList)
        {
            return forceList.ForceListUnits.Sum(f => f.Unit?.DPCost ?? 0)
                + forceList.ForceListAssets.Sum(f => f.Asset?.DpCost ?? 0);
        }
        public async Task<bool> AddUnitAsync(Guid forceListId, Guid unitId, bool includeTesting = false)
        {
            var forceList = await _forceListRepository.GetByIdWithUnitsAsync(forceListId);
            var unit = await _unitService.GetUnitTrackedAsync(unitId);

            if (unit.Status != 0 && !(includeTesting && unit.Status == 1))
                return false;

            forceList.ForceListUnits.Add(new ForceListUnit
            {
                ForceListId = forceListId,
                UnitId = unitId,
                Unit = unit
            });

            forceList.CurrentDp = CalculateDp(forceList);

            var (usedSp, maxSp) = CalculateSp(forceList.ForceListUnits);

            forceList.CurrentSp = usedSp;

            forceList.MaxSp = maxSp;

            forceList.UpdatedAt = DateTime.UtcNow;

            await _forceListRepository.SaveAsync();
            return true;
        }

        public async Task RemoveUnitAsync(Guid forceListId, Guid unitId)
        {
            var forceList = await _forceListRepository.GetByIdWithUnitsAsync(forceListId);

            var flu = forceList.ForceListUnits.FirstOrDefault(f => f.UnitId == unitId);

            if (flu == null)
                return;

            forceList.ForceListUnits.Remove(flu);

            forceList.CurrentDp = CalculateDp(forceList);

            var (usedSp, maxSp) = CalculateSp(forceList.ForceListUnits);

            forceList.CurrentSp = usedSp;
            forceList.MaxSp = maxSp;

            forceList.UpdatedAt = DateTime.UtcNow;

            await _forceListRepository.SaveAsync();
        }

        public async Task AddAsset(Guid forceListId, Guid assetId, bool includeTesting = false)
        {
            var forceList = await _forceListRepository.GetByIdWithUnitsAsync(forceListId);
            var asset = await _assetService.GetEntityByIdAsync(assetId);
            if (asset is null || (asset.Status != 0 && !(includeTesting && asset.Status == 1)))
                throw new KeyNotFoundException($"Asset {assetId} not found or unavailable.");
            forceList.ForceListAssets.Add(new ForceListAsset
            {
                ForceListId = forceListId,
                AssetId = assetId,
                Asset = asset
            });
            forceList.CurrentDp = CalculateDp(forceList);
            forceList.UpdatedAt = DateTime.UtcNow;
            await _forceListRepository.SaveAsync();
        }

        public async Task RemoveAsset(Guid forceListId, Guid assetId)
        {
            var forceList = await _forceListRepository.GetByIdWithUnitsAsync(forceListId);
            var fla = forceList.ForceListAssets.FirstOrDefault(f => f.AssetId == assetId);
            if (fla == null)
                return;
            forceList.ForceListAssets.Remove(fla);
            forceList.CurrentDp = CalculateDp(forceList);
            forceList.UpdatedAt = DateTime.UtcNow;
            await _forceListRepository.SaveAsync();
        }
        public async Task<(bool isValid, List<string> errors)> ValidateAsync(Guid forceListId)
        {
            var forceList = await _forceListRepository.GetByIdWithUnitsAsync(forceListId);

            bool valid = forceList.Validate(out var errors);
            return (valid, errors);
        }
    }
}
