using InventarioDespacho.Domain.Common;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Catálogo de unidades de medida (Unidad, Kilogramo, Gramo, Litro...). El usuario
/// debe poder agregar nuevas sin tocar código (sección 6 del documento de arquitectura).
/// </summary>
public class ProductUnit : IEntity
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Abbreviation { get; set; }
    public bool IsActive { get; set; } = true;
}
