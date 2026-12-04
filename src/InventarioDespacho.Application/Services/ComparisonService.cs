using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa la sección 14 del documento de arquitectura: variación % entre el
/// período actual y el anterior, con manejo explícito de los dos casos borde que
/// pide el documento — división por cero y ausencia de historial suficiente.
/// </summary>
public class ComparisonService : IComparisonService
{
    private readonly IProductRepository _products;
    private readonly IInventoryMovementRepository _movements;

    public ComparisonService(IProductRepository products, IInventoryMovementRepository movements)
    {
        _products = products;
        _movements = movements;
    }

    public async Task<Result<PeriodComparisonDto>> CompareAsync(int productId, ComparisonPeriod period, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdWithDetailsAsync(productId, cancellationToken);
        if (product is null)
        {
            return Result.Failure<PeriodComparisonDto>("El producto seleccionado ya no existe.");
        }

        var (currentFrom, currentTo, previousFrom, previousTo) = GetRanges(period);

        var currentValue = await _movements.GetConsumptionQuantityAsync(productId, currentFrom, currentTo, cancellationToken);
        var previousValue = await _movements.GetConsumptionQuantityAsync(productId, previousFrom, previousTo, cancellationToken);

        var (percentage, trend) = CalculateVariation(currentValue, previousValue);

        return Result.Success(new PeriodComparisonDto(
            product.Name,
            product.BaseUnit.Abbreviation,
            period,
            currentFrom,
            currentTo,
            previousFrom,
            previousTo,
            currentValue,
            previousValue,
            percentage,
            trend));
    }

    /// <summary>
    /// Variación % = ((Actual - Anterior) / Anterior) × 100 (fórmula exacta de la
    /// sección 14). Casos borde manejados explícitamente:
    ///  - Anterior = 0 y Actual = 0 → sin consumo en ningún período: "Sin variación", sin porcentaje.
    ///  - Anterior = 0 y Actual &gt; 0 → no hay base de comparación (división por cero
    ///    evitada a propósito): "Sin historial suficiente para calcular variación", sin porcentaje.
    ///  - Anterior &gt; 0 → cálculo normal.
    /// Nunca se "inventa" un porcentaje cuando no hay base real para calcularlo.
    /// </summary>
    private static (decimal? Percentage, string Trend) CalculateVariation(decimal currentValue, decimal previousValue)
    {
        if (previousValue == 0)
        {
            return currentValue == 0
                ? (null, "Sin variación")
                : (null, "Sin historial suficiente para calcular variación");
        }

        var percentage = (currentValue - previousValue) / previousValue * 100m;

        var trend = percentage switch
        {
            > 0 => "Aumento",
            < 0 => "Disminución",
            _ => "Sin variación"
        };

        return (percentage, trend);
    }

    /// <summary>
    /// Ventanas móviles de igual longitud terminando hoy — ver nota en
    /// <see cref="ComparisonPeriod"/> sobre por qué no se usan meses/años de
    /// calendario.
    /// </summary>
    private static (DateTime CurrentFrom, DateTime CurrentTo, DateTime PreviousFrom, DateTime PreviousTo) GetRanges(ComparisonPeriod period)
    {
        var lengthInDays = period switch
        {
            ComparisonPeriod.Day => 1,
            ComparisonPeriod.Week => 7,
            ComparisonPeriod.Month => 30,
            ComparisonPeriod.Year => 365,
            _ => throw new ArgumentOutOfRangeException(nameof(period))
        };

        var today = DateTime.Today;
        var endOfToday = today.AddDays(1).AddTicks(-1);

        var currentFrom = today.AddDays(-(lengthInDays - 1));
        var currentTo = endOfToday;

        var previousTo = currentFrom.AddTicks(-1);
        var previousFrom = currentFrom.AddDays(-lengthInDays);

        return (currentFrom, currentTo, previousFrom, previousTo);
    }
}
