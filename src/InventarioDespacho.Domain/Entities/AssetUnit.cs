using InventarioDespacho.Domain.Common;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Unidad física individual de un producto reutilizable con seguimiento por
/// unidad (ej. "escoba #3, dañada"). Solo existe para productos con
/// <see cref="Product.TrackIndividualUnits"/> = true (decisión #1 del documento
/// de arquitectura).
/// </summary>
public class AssetUnit : IEntity
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public required string AssetCode { get; set; }
    public AssetStatus Status { get; set; } = AssetStatus.Disponible;

    public int? AssignedPersonId { get; set; }
    public Person? AssignedPerson { get; set; }

    public string? Notes { get; set; }
    public DateTime? RegisteredAt { get; set; }
    public DateTime? RetiredAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    /// <summary>Historial de fotos de estado (Feature 2 — código de barras/fotos/asignación). Orden cronológico vía TakenAt.</summary>
    public ICollection<AssetUnitPhoto> Photos { get; set; } = new List<AssetUnitPhoto>();

    /// <summary>
    /// Historial de asignaciones a personas (Feature 3). <see cref="AssignedPersonId"/>
    /// sigue siendo la forma rápida de saber "quién lo tiene ahora" sin tener que
    /// filtrar esta colección, pero la trazabilidad completa (quién lo tuvo antes,
    /// desde/hasta cuándo) vive acá — el mismo espíritu que ya usa
    /// <see cref="InventoryMovement"/> para los consumibles.
    /// </summary>
    public ICollection<AssetAssignmentLog> AssignmentLogs { get; set; } = new List<AssetAssignmentLog>();
}
