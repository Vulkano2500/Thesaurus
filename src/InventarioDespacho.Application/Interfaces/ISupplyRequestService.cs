using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

/// <summary>
/// Casos de uso del portal de solicitudes de suministro (ver documento de
/// implementación del portal). Se usa tanto desde las páginas Blazor (crear,
/// consultar por código) como desde la vista de escritorio (listar pendientes,
/// aprobar, rechazar) — es el mismo contrato de Application para ambos
/// consumidores, sin una capa REST/API intermedia (decisión ya tomada: Blazor
/// Server inyecta los servicios de Application directamente).
/// </summary>
public interface ISupplyRequestService
{
    /// <summary>Crea una solicitud en estado Pendiente y genera su código de seguimiento.</summary>
    Task<Result<SupplyRequestResultDto>> CreateAsync(SupplyRequestFormDto form, CancellationToken cancellationToken = default);

    /// <summary>Solicitudes pendientes, para la vista de escritorio.</summary>
    Task<IReadOnlyList<SupplyRequestDto>> GetPendingAsync(CancellationToken cancellationToken = default);

    /// <summary>Historial reciente (cualquier estado), para la vista de escritorio.</summary>
    Task<IReadOnlyList<SupplyRequestDto>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default);

    /// <summary>Para que la página "/estado/{codigo}" del portal muestre el estado actual. Null si el código no existe.</summary>
    Task<SupplyRequestDto?> GetByTrackingCodeAsync(string trackingCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Aprueba la solicitud. Si tiene un producto vinculado, genera
    /// automáticamente un InventoryMovement de Consumo reutilizando
    /// IInventoryMovementService (nunca un camino paralelo para descontar
    /// stock) — y si el stock es insuficiente, la aprobación falla con el mismo
    /// mensaje que ya usa esa validación en cualquier otro lado del sistema.
    /// </summary>
    Task<Result> ApproveAsync(int id, string? notes, CancellationToken cancellationToken = default);

    Task<Result> RejectAsync(int id, string? notes, CancellationToken cancellationToken = default);
}
