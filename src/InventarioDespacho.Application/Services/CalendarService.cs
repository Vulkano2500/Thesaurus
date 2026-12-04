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

    public CalendarService(IInventoryMovementRepository movements, IProductRepository products)
    {
        _movements = movements;
        _products = products;
    }

    public async Task<CalendarMonthDto> GetMonthAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var firstDay = new DateTime(year, month, 1);
        var daysInMonth = DateTime.DaysInMonth(year, month);
        var lastDay = firstDay.AddDays(daysInMonth - 1);
        var endOfLastDay = lastDay.AddDays(1).AddTicks(-1);

        var movements = await _movements.GetConsumptionInRangeAsync(firstDay, endOfLastDay, cancellationToken);
        var products = await _products.SearchAsync(searchText: null, categoryId: null, includeInactive: false, cancellationToken);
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

    /// <summary>Marcadores de vencimiento real registrado en el producto.</summary>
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
