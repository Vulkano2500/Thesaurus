using InventarioDespacho.Domain.Common;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Tabla central del sistema: todo el stock se calcula en tiempo real a partir de
/// estos movimientos (sección 8 del documento de arquitectura, decisión #4 —
/// no existe una tabla de stock cacheado).
/// </summary>
public class InventoryMovement : IEntity
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public MovementType MovementType { get; set; }
    public decimal Quantity { get; set; }

    public int UnitId { get; set; }
    public ProductUnit Unit { get; set; } = null!;

    public DateTime Date { get; set; } = DateTime.Now;

    /// <summary>Persona que consumió/usó el producto. Nulo en movimientos que no aplican (ej. Entrada por compra).</summary>
    public int? ResponsiblePersonId { get; set; }
    public Person? ResponsiblePerson { get; set; }

    /// <summary>Usuario del sistema que registró el movimiento (para auditoría; el sistema es de un único puesto en la v1 local).</summary>
    public string? RegisteredByUserId { get; set; }

    public string? Reason { get; set; }
    public string? Notes { get; set; }

    /// <summary>
    /// Correlaciona movimientos generados en una misma operación multi-producto
    /// (sección 9). No es una relación a otra tabla — ver decisión #2.
    /// </summary>
    public Guid? BatchId { get; set; }

    /// <summary>Si el movimiento vino de una compra, referencia a la línea que lo generó.</summary>
    public int? PurchaseLineId { get; set; }
    public PurchaseLine? PurchaseLine { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
