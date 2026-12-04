using InventarioDespacho.Domain.Common;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Solicitud de suministro creada desde el portal web de red local (ver
/// documento de implementación del portal). Vive en Domain como cualquier otra
/// entidad del sistema —el hecho de que se origine desde una página Blazor en
/// vez de la app de escritorio no la hace "menos parte" del dominio: una vez
/// aprobada, genera el mismo InventoryMovement que cualquier otro consumo.
/// </summary>
public class SupplyRequest : IEntity
{
    public int Id { get; set; }

    /// <summary>
    /// Nombre de quien solicita. El portal no tiene inicio de sesión (uso
    /// interno en red local, sin datos sensibles del lado del solicitante), así
    /// que es texto libre y no un vínculo obligatorio a <see cref="Person"/> —
    /// evita fricción para pedir algo rápido desde el celular.
    /// </summary>
    public required string RequestedByName { get; set; }

    /// <summary>
    /// Si el ítem solicitado corresponde a un producto ya existente en el
    /// catálogo, se vincula aquí: permite, al aprobar, generar automáticamente
    /// un InventoryMovement de tipo Consumo reutilizando
    /// IInventoryMovementService (nunca se duplica esa lógica). Si es null, es
    /// un pedido "libre" descrito en <see cref="Description"/> — por ejemplo,
    /// algo que todavía no existe como producto registrado en el catálogo.
    /// </summary>
    public int? ProductId { get; set; }
    public Product? Product { get; set; }

    public required string Description { get; set; }

    public decimal Quantity { get; set; } = 1;

    public SupplyRequestStatus Status { get; set; } = SupplyRequestStatus.Pendiente;

    public DateTime RequestedAt { get; set; } = DateTime.Now;
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNotes { get; set; }

    /// <summary>
    /// Si la aprobación generó un movimiento de inventario (solo aplica cuando
    /// <see cref="ProductId"/> no es null), se guarda su Id acá — permite, desde
    /// la vista de escritorio, navegar directo al movimiento generado en vez de
    /// tener que buscarlo por fecha/producto.
    /// </summary>
    public int? GeneratedMovementId { get; set; }

    /// <summary>
    /// Código corto mostrado a quien solicitó (ej. "SOL-0007"), para que pueda
    /// volver a abrir la página de estado y consultarlo sin necesitar una
    /// cuenta. Único en toda la tabla (índice en SupplyRequestConfiguration).
    /// </summary>
    public required string TrackingCode { get; set; }
}
