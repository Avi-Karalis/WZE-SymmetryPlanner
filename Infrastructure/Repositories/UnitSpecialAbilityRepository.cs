using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Interfaces;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Repositories;
public class UnitSpecialAbilityRepository : GenericRepository<UnitSpecialAbility>, IUnitSpecialAbilityRepository {
    private readonly ApplicationDbContext _context;
    public UnitSpecialAbilityRepository(ApplicationDbContext context) : base(context) { _context = context; }

    public async Task<IEnumerable<UnitSpecialAbility>> GetAllVisibleAsync(bool includeTesting) =>
        await _context.UnitSpecialAbilities
            .Where(u => u.DeletedAt == null && (u.Status == 0 || (includeTesting && u.Status == 1)))
            .ToListAsync();

    public async Task<UnitSpecialAbility?> GetVisibleByIdAsync(Guid id, bool includeTesting) =>
        await _context.UnitSpecialAbilities
            .FirstOrDefaultAsync(u => u.Id == id && u.DeletedAt == null && (u.Status == 0 || (includeTesting && u.Status == 1)));

    public async Task<IEnumerable<UnitSpecialAbility>> GetByNameAsync(string name, bool includeTesting) =>
        await _context.UnitSpecialAbilities
            .Where(u => u.Name.Contains(name) && u.DeletedAt == null && (u.Status == 0 || (includeTesting && u.Status == 1)))
            .ToListAsync();

    public async Task<UnitSpecialAbility?> GetByIdAsync(Guid id) =>
        await _context.UnitSpecialAbilities
            .FirstOrDefaultAsync(u => u.Id == id && u.DeletedAt == null);
}