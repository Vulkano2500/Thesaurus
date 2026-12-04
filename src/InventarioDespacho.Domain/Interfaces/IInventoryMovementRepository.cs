using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Domain.Interfaces;

public interface IInventoryMovementRepository : IRepository<InventoryMovement>
{
    /// <summary>Movimientos más recientes de un producto, con Unit y Person cargados, para mostrar en la UI.</summary>
    Task<IReadOnlyList<InventoryMovement>> GetRecentByProductAsync(int productId, int count, CancellationToken cancellationToken = default);

    /// <summary>Movimientos de tipo Consumo de una persona en un rango de fechas, con Product/Category/Unit cargados.</summary>
    Task<IReadOnlyList<InventoryMovement>> GetConsumptionByPersonAsync(int personId, DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Todos los movimientos de tipo Consumo en un rango de fechas, con Person y Product/Category cargados — para comparar entre personas y para el Dashboard.</summary>
    Task<IReadOnlyList<InventoryMovement>> GetConsumptionInRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>
    /// Suma de cantidades consumidas de UN producto en un rango de fechas. A
    /// diferencia de las consultas anteriores (que cuentan movimientos), aquí sí
    /// es válido sumar cantidades porque todas comparten el mismo producto y, por
    /// lo tanto, la misma unidad (sección 14 del documento de arquitectura).
    /// </summary>
    Task<decimal> GetConsumptionQuantityAsync(int productId, DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Movimientos de consumo de UN producto en un rango, sin agregar — para calcular la predicción de agotamiento día a día (sección 15).</summary>
    Task<IReadOnlyList<InventoryMovement>> GetConsumptionByProductAsync(int productId, DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>
    /// Historial de movimientos con los filtros de la sección 18 (fecha
    /// inicial/final, categoría, producto, persona, tipo de movimiento), todos
    /// opcionales y combinables. Usada por la pantalla de Reportes.
    /// </summary>
    Task<IReadOnlyList<InventoryMovement>> GetHistoryAsync(
        DateTime? from, DateTime? to, int? categoryId, int? productId, int? personId, MovementType? movementType,
        CancellationToken cancellationToken = default);
}
