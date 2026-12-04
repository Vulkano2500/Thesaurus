using InventarioDespacho.Domain.Common;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Encabezado de una compra. Cada línea (<see cref="PurchaseLine"/>) genera
/// automáticamente un InventoryMovement de tipo Entrada (sección 11).
/// </summary>
public class Purchase : IEntity
{
    public int Id { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;

    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public string? InvoiceNumber { get; set; }

    public int? ResponsiblePersonId { get; set; }
    public Person? ResponsiblePerson { get; set; }

    public string? Notes { get; set; }
    public decimal TotalAmount { get; set; }

    public ICollection<PurchaseLine> Lines { get; set; } = new List<PurchaseLine>();
}
