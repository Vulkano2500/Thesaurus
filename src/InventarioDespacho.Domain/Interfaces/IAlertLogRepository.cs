using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Domain.Interfaces;

public interface IAlertLogRepository : IRepository<AlertLog>
{
    /// <summary>Alerta activa (no descartada) de un tipo puntual para un producto, si existe. Evita duplicar alertas.</summary>
    Task<AlertLog?> GetActiveAsync(int productId, AlertType alertType, CancellationToken cancellationToken = default);

    /// <summary>Todas las alertas activas de un producto, para poder auto-resolverlas cuando el stock se normaliza.</summary>
    Task<IReadOnlyList<AlertLog>> GetActiveForProductAsync(int productId, CancellationToken cancellationToken = default);
}
