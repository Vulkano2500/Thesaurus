using InventarioDespacho.Domain.Common;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Línea de una compra. Genera automáticamente un <see cref="InventoryMovement"/>
/// de tipo Entrada al confirmarse la compra (sección 11).
/// </summary>
public class PurchaseLine : IEntity
{
    public int Id { get; set; }

    public int PurchaseId { get; set; }
    public Purchase Purchase { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public decimal Quantity { get; set; }

    public int UnitId { get; set; }
    public ProductUnit Unit { get; set; } = null!;

    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public InventoryMovement? Movement { get; set; }
}
