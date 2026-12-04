using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>Consumo por categoría en los últimos <paramref name="days"/> días.</summary>
    Task<IReadOnlyList<CategoryConsumptionDto>> GetConsumptionByCategoryAsync(int days = 30, CancellationToken cancellationToken = default);

    /// <summary>Movimientos de consumo por día en los últimos <paramref name="days"/> días.</summary>
    Task<IReadOnlyList<DailyConsumptionDto>> GetDailyConsumptionAsync(int days = 30, CancellationToken cancellationToken = default);

    /// <summary>Los <paramref name="top"/> productos con más movimientos de consumo en los últimos <paramref name="days"/> días.</summary>
    Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(int days = 30, int top = 5, CancellationToken cancellationToken = default);

    /// <summary>Evolución del consumo mes a mes, los últimos <paramref name="months"/> meses.</summary>
    Task<IReadOnlyList<MonthlyConsumptionDto>> GetMonthlyEvolutionAsync(int months = 6, CancellationToken cancellationToken = default);
}
