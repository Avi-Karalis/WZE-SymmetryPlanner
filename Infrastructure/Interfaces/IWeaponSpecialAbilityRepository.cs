using Domain.Entities;

namespace Infrastructure.Interfaces {
    public interface IWeaponSpecialAbilityRepository : IGenericRepository<WeaponSpecialAbility> {
        Task<IEnumerable<WeaponSpecialAbility>> GetAllVisibleAsync(bool includeTesting);
        Task<WeaponSpecialAbility?> GetVisibleByIdAsync(Guid id, bool includeTesting);
        Task<IEnumerable<WeaponSpecialAbility>> GetByNameAsync(string name, bool includeTesting);
    }
}
