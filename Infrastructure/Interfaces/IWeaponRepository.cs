using Domain.Entities;

namespace Infrastructure.Interfaces {
    public interface IWeaponRepository : IGenericRepository<Weapon> {
        Task<Weapon?> GetFullByIdAsync(Guid id, bool includeTesting);
        Task<IEnumerable<Weapon>> GetAllFullAsync(bool includeTesting);
    }
}
