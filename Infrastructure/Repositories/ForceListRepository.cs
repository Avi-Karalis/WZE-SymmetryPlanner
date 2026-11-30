using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;


namespace Infrastructure.Repositories {
    public class ForceListRepository :GenericRepository<ForceList>, IForceListRepository {
        private readonly ApplicationDbContext _context;

        public ForceListRepository(ApplicationDbContext context) : base(context){
            _context = context;
        }


        public async Task AddAsync(ForceList forceList) {
            _context.ForceLists.Add(forceList);
            await _context.SaveChangesAsync();
        }
        public Task<Allegiance> GetAllegianceAsync(AllegianceType type) =>
            _context.Allegiances.SingleAsync(allegiance => allegiance.Type == type);

        public async Task<ForceList> GetByIdWithUnitsAsync(Guid id) {
            return await _context.ForceLists
                .Include(f => f.Allegiance)
                .Include(f => f.ForceListUnits)
                    .ThenInclude(flu => flu.Unit)
                        .ThenInclude(u => u.UnitWeapon)
                            .ThenInclude(uw => uw.Weapon)
                                .ThenInclude(w => w.WeaponWeaponSpecialAbility)
                                    .ThenInclude(wwsa => wwsa.WeaponSpecialAbility)
                .Include(f => f.ForceListUnits)
                    .ThenInclude(flu => flu.Unit)
                        .ThenInclude(u => u.UnitUnitSpecialAbilities)
                            .ThenInclude(uusa => uusa.UnitSpecialAbility)
                .Include(f=> f.ForceListAssets)
                    .ThenInclude(fla => fla.Asset)
                .FirstOrDefaultAsync(f => f.Id == id && f.DeletedAt == null)
                ?? throw new KeyNotFoundException("Force list not found");
        }
        public Task<ForceList?> GetForSyncAsync(Guid id) => _context.ForceLists
            .Include(f => f.Allegiance)
            .Include(f => f.ForceListUnits)
                .ThenInclude(flu => flu.Unit)
            .Include(f => f.ForceListAssets)
                .ThenInclude(fla => fla.Asset)
            .FirstOrDefaultAsync(f => f.Id == id);

        public Task<Guid?> GetOwnerIdAsync(Guid id) => _context.ForceLists
            .Where(f => f.Id == id && f.DeletedAt == null)
            .Select(f => (Guid?)f.UserId)
            .FirstOrDefaultAsync();
        public async Task<IEnumerable<ForceList>> GetAllWithUnitsAsync(Guid userId) {
            return await _context.ForceLists
                .Where(f => f.DeletedAt == null && f.UserId == userId)
                .Include(f => f.Allegiance)
                .Include(f => f.ForceListAssets)
                    .ThenInclude(fla => fla.Asset)
                .Include(f => f.ForceListUnits)
                    .ThenInclude(flu => flu.Unit)
                .ToListAsync();
        }

        public async Task<IEnumerable<ForceList>> GetAllDeletedAsync() {
            return await _context.ForceLists
                .Where(f => f.DeletedAt != null)
                .Include(f => f.Allegiance)
                .Include(f => f.User)
                .Include(f=> f.ForceListAssets)
                    .ThenInclude(fla => fla.Asset)
                .Include(f => f.ForceListUnits)
                    .ThenInclude(flu => flu.Unit)
                .OrderByDescending(f => f.DeletedAt)
                .ToListAsync();
        }

        public async Task<Unit> GetUnitByIdAsync(Guid unitId) {
            return await _context.Units
                .Include(u => u.UnitWeapon)
                .Include(u => u.UnitUnitSpecialAbilities)
                .FirstAsync(u => u.Id == unitId && u.DeletedAt == null);
        }

    }

}
