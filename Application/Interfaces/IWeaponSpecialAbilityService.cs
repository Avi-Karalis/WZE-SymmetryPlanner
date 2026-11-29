using Domain.Entities;
using Application.DTOs;
namespace Application.Interfaces;
public interface IWeaponSpecialAbilityService : IGenericService<WeaponSpecialAbility, WeaponSpecialAbilityReadDto, WeaponSpecialAbilityCreateDto, WeaponSpecialAbilityUpdateDto> {
    Task<IEnumerable<WeaponSpecialAbilityReadDto>> GetAllVisibleAsync(bool includeTesting);
    Task<WeaponSpecialAbilityReadDto?> GetVisibleByIdAsync(Guid id, bool includeTesting);
    Task<IEnumerable<WeaponSpecialAbilityReadDto>> GetByNameAsync(string name, bool includeTesting);
}