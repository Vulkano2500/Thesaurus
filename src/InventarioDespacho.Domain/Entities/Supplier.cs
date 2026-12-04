using InventarioDespacho.Domain.Common;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Proveedor de productos (sección 12 del documento de arquitectura).
/// </summary>
public class Supplier : IEntity
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? CompanyName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ProductSupplier> Products { get; set; } = new List<ProductSupplier>();
    public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
}
