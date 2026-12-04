namespace InventarioDespacho.Application.DTOs;

public record PersonDto(int Id, string FirstName, string LastName, bool IsActive = true);
