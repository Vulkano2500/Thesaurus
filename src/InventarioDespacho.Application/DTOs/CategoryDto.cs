namespace InventarioDespacho.Application.DTOs;

/// <summary>DTO de lectura, para listas y combos.</summary>
public record CategoryDto(
    int Id,
    string Name,
    string? Description,
    int? ParentCategoryId,
    string? ParentCategoryName,
    bool IsActive);

/// <summary>DTO de escritura, usado tanto para crear como para editar.</summary>
public record CategoryFormDto(
    int? Id,
    string Name,
    string? Description,
    int? ParentCategoryId);
