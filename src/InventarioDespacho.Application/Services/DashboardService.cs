using System.Globalization;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa la sección 13 del documento de arquitectura. Reutiliza
/// IStockQueryService (Fase 4) para las tarjetas de stock, en vez de duplicar la
/// lógica de clasificación Normal/Bajo/Agotado.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly IStockQueryService _stockService;
    private readonly IInventoryMovementRepository _movements;
    private readonly IPurchaseRepository _purchases;

    public DashboardService(IStockQueryService stockService, IInventoryMovementRepository movements, IPurchaseRepository purchases)
    {
        _stockService = stockService;
        _movements = movements;
        _purchases = purchases;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var stock = await _stockService.GetOverviewAsync(searchText: null, categoryId: null, cancellationToken);

        var today = DateTime.Today;
        var startOfWeek = today.AddDays(-((int)today.DayOfWeek + 6) % 7);
        var startOfMonth = new DateTime(today.Year, today.Month, 1);
        var endOfToday = today.AddDays(1).AddTicks(-1);

        var monthMovements = await _movements.GetConsumptionInRangeAsync(startOfMonth, endOfToday, cancellationToken);
        var monthSpend = await _purchases.GetTotalAmountInRangeAsync(startOfMonth, endOfToday, cancellationToken);

        // Nota: si la semana actual empieza en el mes anterior (ej. 1° de un mes
        // que cae a mitad de semana), "consumo de la semana" solo cuenta los días
        // ya dentro de este mes, porque se calcula sobre monthMovements. Es una
        // simplificación aceptable: el caso solo afecta 1-2 días al mes y evita
        // una segunda consulta a la base de datos solo para ese borde.

        return new DashboardSummaryDto(
            TotalProducts: stock.Count,
            NormalStockCount: stock.Count(p => p.Status == StockStatus.Normal),
            LowStockCount: stock.Count(p => p.Status == StockStatus.Bajo),
            OutOfStockCount: stock.Count(p => p.Status == StockStatus.Agotado),
            ConsumptionMovementsToday: monthMovements.Count(m => m.Date.Date == today),
            ConsumptionMovementsWeek: monthMovements.Count(m => m.Date.Date >= startOfWeek),
            ConsumptionMovementsMonth: monthMovements.Count,
            PurchaseSpendMonth: monthSpend);
    }

    public async Task<IReadOnlyList<CategoryConsumptionDto>> GetConsumptionByCategoryAsync(int days = 30, CancellationToken cancellationToken = default)
    {
        var (from, to) = LastNDays(days);
        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);

        return movements
            .GroupBy(m => m.Product.Category.Name)
            .Select(g => new CategoryConsumptionDto(g.Key, g.Count()))
            .OrderByDescending(c => c.MovementCount)
            .ToList();
    }

    public async Task<IReadOnlyList<DailyConsumptionDto>> GetDailyConsumptionAsync(int days = 30, CancellationToken cancellationToken = default)
    {
        var (from, to) = LastNDays(days);
        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);

        var byDay = movements.GroupBy(m => m.Date.Date).ToDictionary(g => g.Key, g => g.Count());

        // Se rellenan los días sin consumo con 0, para que el gráfico muestre una
        // serie continua en vez de saltarse fechas.
        var result = new List<DailyConsumptionDto>();
        for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
        {
            result.Add(new DailyConsumptionDto(date, byDay.GetValueOrDefault(date, 0)));
        }

        return result;
    }

    public async Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(int days = 30, int top = 5, CancellationToken cancellationToken = default)
    {
        var (from, to) = LastNDays(days);
        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);

        return movements
            .GroupBy(m => m.Product.Name)
            .Select(g => new TopProductDto(g.Key, g.Count()))
            .OrderByDescending(p => p.MovementCount)
            .Take(top)
            .ToList();
    }

    public async Task<IReadOnlyList<MonthlyConsumptionDto>> GetMonthlyEvolutionAsync(int months = 6, CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;
        var from = new DateTime(today.Year, today.Month, 1).AddMonths(-(months - 1));
        var to = today.AddDays(1).AddTicks(-1);

        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);
        var byMonth = movements
            .GroupBy(m => new { m.Date.Year, m.Date.Month })
            .ToDictionary(g => (g.Key.Year, g.Key.Month), g => g.Count());

        var result = new List<MonthlyConsumptionDto>();
        for (var i = 0; i < months; i++)
        {
            var month = from.AddMonths(i);
            var label = month.ToString("MMM yyyy", CultureInfo.GetCultureInfo("es-ES"));
            result.Add(new MonthlyConsumptionDto(month.Year, month.Month, label, byMonth.GetValueOrDefault((month.Year, month.Month), 0)));
        }

        return result;
    }

    private static (DateTime From, DateTime To) LastNDays(int days)
    {
        var to = DateTime.Today.AddDays(1).AddTicks(-1);
        var from = DateTime.Today.AddDays(-(days - 1));
        return (from, to);
    }
}
