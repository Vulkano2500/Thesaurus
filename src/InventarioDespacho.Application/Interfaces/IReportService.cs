using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Application.Interfaces;

/// <summary>
/// Sección 18 del documento de arquitectura. Deliberadamente NO duplica dos
/// reportes que ya tienen pantalla propia con mejor UX: "Inventario actual"
/// (pantalla Inventario, Fase 4 — usar IStockQueryService directamente) y
/// "Consumo por persona" (pantalla dedicada, Fase 6 — usar IConsumptionReportService).
/// Los demás reportes de la sección 18 sí se implementan acá.
/// </summary>
public interface IReportService
{
    /// <summary>Historial de movimientos con los 5 filtros de la sección 18, todos opcionales y combinables.</summary>
    Task<IReadOnlyList<MovementHistoryDto>> GetMovementHistoryAsync(
        DateTime? from, DateTime? to, int? categoryId, int? productId, int? personId, MovementType? movementType,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryConsumptionDto>> GetConsumptionByCategoryAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductConsumptionDto>> GetConsumptionByProductAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(DateTime from, DateTime to, int top, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MonthlyConsumptionDto>> GetConsumptionEvolutionAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>
    /// Variación de consumo de todos los productos con actividad en el rango,
    /// comparado contra el rango anterior de igual longitud, ordenados de mayor
    /// aumento a mayor disminución. La pantalla toma los primeros N para
    /// "mayor aumento" y los últimos N para "mayor disminución".
    /// </summary>
    Task<IReadOnlyList<ProductVariationDto>> GetProductVariationsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Productos cuya predicción de agotamiento (Fase 10) cae dentro de maxDaysRemaining días. Solo productos con datos suficientes — nunca se inventa una predicción.</summary>
    Task<IReadOnlyList<NearDepletionDto>> GetNearDepletionAsync(int maxDaysRemaining, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PurchaseDto>> GetPurchasesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    Task<SpendSummaryDto> GetSpendSummaryAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
