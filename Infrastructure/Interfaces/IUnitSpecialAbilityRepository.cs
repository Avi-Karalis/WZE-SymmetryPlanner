using Domain.Entities;

namespace Infrastructure.Interfaces {
    public interface IUnitSpecialAbilityRepository : IGenericRepository<UnitSpecialAbility> {
        Task<IEnumerable<UnitSpecialAbility>> GetAllVisibleAsync(bool includeTesting);
        Task<UnitSpecialAbility?> GetVisibleByIdAsync(Guid id, bool includeTesting);
        Task<IEnumerable<UnitSpecialAbility>> GetByNameAsync(string name, bool includeTesting);
    }
}
