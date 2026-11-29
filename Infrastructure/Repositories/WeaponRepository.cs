using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Repositories {
    public class WeaponRepository : GenericRepository<Weapon>, IWeaponRepository {
        private readonly ApplicationDbContext _context;

        public WeaponRepository(ApplicationDbContext context) : base(context) {
            _context = context;
        }
        public async Task<Weapon?> GetFullByIdAsync(Guid id, bool includeTesting) {
            return await _context.Weapons
                .Where(w => w.Id == id && w.DeletedAt == null && (w.Status == 0 || (includeTesting && w.Status == 1)))
                .Include(w => w.WeaponWeaponSpecialAbility!.Where(link => link.WeaponSpecialAbility.Status == 0 || (includeTesting && link.WeaponSpecialAbility.Status == 1)))
                    .ThenInclude(wwsa => wwsa.WeaponSpecialAbility)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<Weapon>> GetAllFullAsync(bool includeTesting) {
            return await _context.Weapons
                .Where(w => w.DeletedAt == null && (w.Status == 0 || (includeTesting && w.Status == 1)))
                .Include(w => w.WeaponWeaponSpecialAbility!.Where(link => link.WeaponSpecialAbility.Status == 0 || (includeTesting && link.WeaponSpecialAbility.Status == 1)))
                    .ThenInclude(wwsa => wwsa.WeaponSpecialAbility)
                .ToListAsync();
        }
    }
}
