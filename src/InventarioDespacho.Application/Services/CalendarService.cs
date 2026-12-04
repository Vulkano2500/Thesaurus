using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa la sección 17 del documento de arquitectura. Reutiliza los mismos
/// DTOs de agregación que Dashboard (CategoryConsumptionDto) y Consumo por
/// persona (ProductConsumptionDto), en vez de duplicar tipos equivalentes.
/// </summary>
public class CalendarService : ICalendarService
{
    private readonly IInventoryMovementRepository _movements;
    private readonly IProductRepository _products;
    private readonly IPredictionService _predictionService;

    public CalendarService(IInventoryMovementRepository movements, IProductRepository products, IPredictionService predictionService)
    {
        _movements = movements;
        _products = products;
        _predictionService = predictionService;
    }

    public async Task<CalendarMonthDto> GetMonthAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var firstDay = new DateTime(year, month, 1);
        var daysInMonth = DateTime.DaysInMonth(year, month);
        var lastDay = firstDay.AddDays(daysInMonth - 1);
        var endOfLastDay = lastDay.AddDays(1).AddTicks(-1);

        var movements = await _movements.GetConsumptionInRangeAsync(firstDay, endOfLastDay, cancellationToken);
        var products = await _products.SearchAsync(searchText: null, categoryId: null, includeInactive: false, cancellationToken);
        var depletionMarkers = await GetDepletionMarkersAsync(products, firstDay, lastDay, cancellationToken);
        var expirationMarkers = GetExpirationMarkers(products, firstDay, lastDay);

        var movementsByDay = movements.GroupBy(m => m.Date.Date).ToDictionary(g => g.Key, g => g.ToList());

        // El "promedio del mes" para clasificar Alto/Bajo/Normal se calcula solo
        // sobre los días QUE TUVIERON consumo — incluir los días sin consumo
        // arrastraría el promedio hacia abajo y distorsionaría la clasificación
        // de los días que sí tuvieron actividad.
        var dailyCounts = movementsByDay.Values.Select(list => list.Count).ToList();
        var averageOnActiveDays = dailyCounts.Count > 0 ? dailyCounts.Average() : 0;

        var days = new List<CalendarDayDto>();
        for (var date = firstDay; date <= lastDay; date = date.AddDays(1))
        {
            var dayMovements = movementsByDay.GetValueOrDefault(date.Date, new List<Domain.Entities.InventoryMovement>());
            var movementCount = dayMovements.Count;

            var byCategory = dayMovements
                .GroupBy(m => m.Product.Category.Name)
                .Select(g => new CategoryConsumptionDto(g.Key, g.Count()))
                .OrderByDescending(c => c.MovementCount)
                .ToList();

            var byProduct = dayMovements
                .GroupBy(m => m.Product)
                .Select(g => new ProductConsumptionDto(
                    g.Key.Id,
                    g.Key.Name,
                    g.Key.Category.Name,
                    g.Sum(m => m.Quantity),
                    g.First().Unit.Abbreviation,
                    g.Count()))
                .OrderByDescending(p => p.MovementCount)
                .ToList();

            days.Add(new CalendarDayDto(
                date,
                movementCount,
                ClassifyLevel(movementCount, averageOnActiveDays),
                byCategory,
                byProduct,
                depletionMarkers.GetValueOrDefault(date.Date, new List<string>()),
                expirationMarkers.GetValueOrDefault(date.Date, new List<string>())));
        }

        return new CalendarMonthDto(year, month, days);
    }

    private static ConsumptionLevel ClassifyLevel(int movementCount, double averageOnActiveDays)
    {
        if (movementCount == 0)
        {
            return ConsumptionLevel.SinConsumo;
        }

        if (averageOnActiveDays <= 0)
        {
            return ConsumptionLevel.Normal;
        }

        if (movementCount > averageOnActiveDays * 1.2)
        {
            return ConsumptionLevel.Alto;
        }

        if (movementCount < averageOnActiveDays * 0.8)
        {
            return ConsumptionLevel.Bajo;
        }

        return ConsumptionLevel.Normal;
    }

    /// <summary>
    /// Calcula, para cada producto Consumible activo, la fecha estimada de
    /// agotamiento (con el período de análisis por defecto de la Fase 10) y
    /// devuelve solo las que caen dentro del mes mostrado — así el calendario
    /// puede señalar "este producto se agotaría este día" (sección 17).
    /// Solo se consideran productos con datos suficientes: si la predicción
    /// devuelve "datos insuficientes", ese producto simplemente no aparece en el
    /// calendario — nunca se inventa una fecha (mismo principio de la Fase 10).
    /// </summary>
    private async Task<IReadOnlyDictionary<DateTime, List<string>>> GetDepletionMarkersAsync(
        IReadOnlyList<Domain.Entities.Product> products, DateTime firstDay, DateTime lastDay, CancellationToken cancellationToken)
    {
        var markers = new Dictionary<DateTime, List<string>>();

        foreach (var product in products.Where(p => p.ProductType == ProductType.Consumible))
        {
            var prediction = await _predictionService.PredictAsync(product.Id, periodDays: 30, cancellationToken);

            if (!prediction.IsSuccess || !prediction.Value.HasSufficientData || prediction.Value.EstimatedDepletionDate is null)
            {
                continue;
            }

            var depletionDate = prediction.Value.EstimatedDepletionDate.Value.Date;
            if (depletionDate < firstDay || depletionDate > lastDay)
            {
                continue;
            }

            if (!markers.TryGetValue(depletionDate, out var list))
            {
                list = new List<string>();
                markers[depletionDate] = list;
            }

            list.Add(product.Name);
        }

        return markers;
    }

    /// <summary>
    /// A diferencia de <see cref="GetDepletionMarkersAsync"/> (una fecha
    /// ESTIMADA a partir del ritmo de consumo), esto es la fecha de
    /// vencimiento que la persona cargó directamente en la ficha del producto
    /// (Product.ExpirationDate) — para consumibles con vencimiento real
    /// (alimentos, medicamentos, químicos de limpieza), no una proyección.
    /// Mostrarla en el calendario ayuda a anticipar el vencimiento y evitar
    /// que algo se eche a perder guardado sin usar.
    /// </summary>
    private static IReadOnlyDictionary<DateTime, List<string>> GetExpirationMarkers(
        IReadOnlyList<Domain.Entities.Product> products, DateTime firstDay, DateTime lastDay)
    {
        var markers = new Dictionary<DateTime, List<string>>();

        foreach (var product in products.Where(p => p.ProductType == ProductType.Consumible && p.ExpirationDate.HasValue))
        {
            var expirationDate = product.ExpirationDate!.Value.Date;
            if (expirationDate < firstDay || expirationDate > lastDay)
            {
                continue;
            }

            if (!markers.TryGetValue(expirationDate, out var list))
            {
                list = new List<string>();
                markers[expirationDate] = list;
            }

            list.Add(product.Name);
        }

        return markers;
    }
}
