using Domain.Entities;
using Application.DTOs;
namespace Application.Interfaces {
    public interface IUnitSpecialAbilityService : IGenericService<UnitSpecialAbility, UnitSpecialAbilityReadDto, UnitSpecialAbilityCreateDto, UnitSpecialAbilityUpdateDto> {
        Task<IEnumerable<UnitSpecialAbilityReadDto>> GetAllVisibleAsync(bool includeTesting);
        Task<UnitSpecialAbilityReadDto?> GetVisibleByIdAsync(Guid id, bool includeTesting);
    }
}
