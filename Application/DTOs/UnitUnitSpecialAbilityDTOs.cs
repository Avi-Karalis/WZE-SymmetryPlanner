
namespace Application.DTOs;
public class UnitSpecialAbilityReadDto {
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string? ValueX { get; set; }
    public string? ValueY { get; set; }
    public string Description { get; set; }
    public sbyte Status { get; set; }
}

public class UnitSpecialAbilityCreateDto {
    public string Name { get; set; }
    public string? ValueX { get; set; }
    public string? ValueY { get; set; }
    public string Description { get; set; }
    [System.ComponentModel.DataAnnotations.Range(0, 1)]
    public sbyte Status { get; set; } = 0;
}

public class UnitSpecialAbilityUpdateDto : UnitSpecialAbilityCreateDto { }


