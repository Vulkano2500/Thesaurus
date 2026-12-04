namespace InventarioDespacho.Application.DTOs;

public record SupplierDto(
    int Id,
    string Name,
    string? CompanyName,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    bool IsActive);

public record SupplierFormDto(
    int? Id,
    string Name,
    string? CompanyName,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes);
