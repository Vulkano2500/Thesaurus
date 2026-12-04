using InventarioDespacho.Domain.Entities;

namespace InventarioDespacho.Domain.Interfaces;

public interface ISupplyRequestRepository : IRepository<SupplyRequest>
{
    /// <summary>Solicitudes pendientes de revisión, para la vista de escritorio, más recientes primero.</summary>
    Task<IReadOnlyList<SupplyRequest>> GetPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Historial reciente de todas las solicitudes (cualquier estado), para la vista de escritorio.</summary>
    Task<IReadOnlyList<SupplyRequest>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca por código de seguimiento — usado por la página pública
    /// "/estado/{codigo}" del portal, sin ningún otro control de acceso (el
    /// código en sí es la única credencial, por diseño: ver restricciones no
    /// funcionales del documento del portal).
    /// </summary>
    Task<SupplyRequest?> GetByTrackingCodeAsync(string trackingCode, CancellationToken cancellationToken = default);

    /// <summary>True si ya existe una solicitud con ese código exacto (para evitar colisiones al generarlo).</summary>
    Task<bool> TrackingCodeExistsAsync(string trackingCode, CancellationToken cancellationToken = default);

    /// <summary>Incluye Product/Category/BaseUnit — necesario al aprobar, para poder generar el InventoryMovement.</summary>
    Task<SupplyRequest?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
}
