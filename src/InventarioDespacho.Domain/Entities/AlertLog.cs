using InventarioDespacho.Domain.Common;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Registro histórico de alertas generadas por el sistema (sección 16 del
/// documento de arquitectura).
/// </summary>
public class AlertLog : IEntity
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public AlertType AlertType { get; set; }
    public required string Message { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.Now;

    public bool IsDismissed { get; set; }
    public DateTime? DismissedAt { get; set; }
}
