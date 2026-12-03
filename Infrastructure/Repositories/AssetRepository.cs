using Infrastructure.Data;
using Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using Domain.Entities;
namespace Infrastructure.Repositories {
    public class AssetRepository : GenericRepository<Asset>, IAssetRepository {
        private readonly ApplicationDbContext _context;

        public AssetRepository(ApplicationDbContext context) : base(context) {
            _context = context;
        }

        public async Task<IEnumerable<Asset>> GetAllVisibleAsync(bool includeTesting) =>
            await _context.Assets
                .Where(a => a.DeletedAt == null && (a.Status == 0 || (includeTesting && a.Status == 1)))
                .ToListAsync();

        public async Task<Asset?> GetVisibleByIdAsync(Guid id, bool includeTesting) =>
            await _context.Assets
                .FirstOrDefaultAsync(a => a.Id == id && a.DeletedAt == null && (a.Status == 0 || (includeTesting && a.Status == 1)));

        public async Task<IEnumerable<Asset>> GetAllByFactionAsync(string faction, bool includeTesting) {
            IQueryable<Asset> assets = _context.Assets
                .Where(a => a.DeletedAt == null && (a.Status == 0 || (includeTesting && a.Status == 1)));
            const string darkLegionPrefix = "Dark Legion - ";
            if (faction.StartsWith(darkLegionPrefix, StringComparison.OrdinalIgnoreCase)) {
                string darkLegionFaction = faction[darkLegionPrefix.Length..].Trim();
                assets = assets.Where(a => a.Faction == darkLegionPrefix +darkLegionFaction || a.Faction == "Necrotech");
            } else {
                assets = assets.Where(a => a.Faction == faction || a.Faction == "General");
            }
            return await assets.ToListAsync();
        }
    }
}
