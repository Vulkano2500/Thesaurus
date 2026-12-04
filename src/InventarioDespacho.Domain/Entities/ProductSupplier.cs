namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Tabla puente muchos-a-muchos: un producto puede tener varios proveedores
/// (sección 12 del documento de arquitectura). Clave compuesta (ProductId, SupplierId),
/// por eso no implementa IEntity.
/// </summary>
public class ProductSupplier
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public bool IsPreferred { get; set; }
    public decimal? LastPurchasePrice { get; set; }
}
