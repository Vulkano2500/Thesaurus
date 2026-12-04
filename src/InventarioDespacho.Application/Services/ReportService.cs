using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa la sección 18 del documento de arquitectura (ver justificación de
/// alcance en IReportService). Reutiliza los mismos DTOs de agregación que
/// Dashboard y Consumo por persona (CategoryConsumptionDto, ProductConsumptionDto,
/// TopProductDto, MonthlyConsumptionDto) en vez de duplicar tipos equivalentes,
/// pero construye sus propias consultas porque los filtros de este reporte usan
/// un rango de fechas explícito elegido por el usuario, no las ventanas fijas
/// (últimos 30 días, últimos 6 meses) que usan el Dashboard y la Fase 9.
/// </summary>
public class ReportService : IReportService
{
    private readonly IInventoryMovementRepository _movements;
    private readonly IPurchaseRepository _purchases;
    private readonly IProductRepository _products;
    private readonly IPredictionService _predictionService;
    private readonly IProductStockCalculator _stockCalculator;

    public ReportService(
        IInventoryMovementRepository movements,
        IPurchaseRepository purchases,
        IProductRepository products,
        IPredictionService predictionService,
        IProductStockCalculator stockCalculator)
    {
        _movements = movements;
        _purchases = purchases;
        _products = products;
        _predictionService = predictionService;
        _stockCalculator = stockCalculator;
    }

    public async Task<IReadOnlyList<MovementHistoryDto>> GetMovementHistoryAsync(
        DateTime? from, DateTime? to, int? categoryId, int? productId, int? personId, MovementType? movementType,
        CancellationToken cancellationToken = default)
    {
        var movements = await _movements.GetHistoryAsync(from, to, categoryId, productId, personId, movementType, cancellationToken);

        return movements.Select(m => new MovementHistoryDto(
            m.Date,
            m.Product.Name,
            m.Product.Category.Name,
            m.MovementType,
            m.Quantity,
            m.Unit.Abbreviation,
            m.ResponsiblePerson is null ? null : $"{m.ResponsiblePerson.FirstName} {m.ResponsiblePerson.LastName}",
            m.Reason,
            m.Notes)).ToList();
    }

    public async Task<IReadOnlyList<CategoryConsumptionDto>> GetConsumptionByCategoryAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);

        return movements
            .GroupBy(m => m.Product.Category.Name)
            .Select(g => new CategoryConsumptionDto(g.Key, g.Count()))
            .OrderByDescending(c => c.MovementCount)
            .ToList();
    }

    public async Task<IReadOnlyList<ProductConsumptionDto>> GetConsumptionByProductAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);

        return movements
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
    }

    public async Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(
        DateTime from, DateTime to, int top, CancellationToken cancellationToken = default)
    {
        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);

        return movements
            .GroupBy(m => m.Product.Name)
            .Select(g => new TopProductDto(g.Key, g.Count()))
            .OrderByDescending(p => p.MovementCount)
            .Take(top)
            .ToList();
    }

    public async Task<IReadOnlyList<MonthlyConsumptionDto>> GetConsumptionEvolutionAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);
        var byMonth = movements
            .GroupBy(m => new { m.Date.Year, m.Date.Month })
            .ToDictionary(g => (g.Key.Year, g.Key.Month), g => g.Count());

        var result = new List<MonthlyConsumptionDto>();
        var cursor = new DateTime(from.Year, from.Month, 1);
        var lastMonth = new DateTime(to.Year, to.Month, 1);

        while (cursor <= lastMonth)
        {
            var label = cursor.ToString("MMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
            result.Add(new MonthlyConsumptionDto(cursor.Year, cursor.Month, label, byMonth.GetValueOrDefault((cursor.Year, cursor.Month), 0)));
            cursor = cursor.AddMonths(1);
        }

        return result;
    }

    public async Task<IReadOnlyList<ProductVariationDto>> GetProductVariationsAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var periodLength = to - from;
        var previousTo = from.AddTicks(-1);
        var previousFrom = from - periodLength - TimeSpan.FromDays(1);

        var currentMovements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);
        var previousMovements = await _movements.GetConsumptionInRangeAsync(previousFrom, previousTo, cancellationToken);

        // Se agrupa por Product.Id (no por la entidad Product) porque currentMovements y
        // previousMovements vienen de dos consultas separadas: aunque sean el mismo producto,
        // pueden ser dos instancias distintas de la entidad, y usar la entidad como clave de
        // diccionario/comparador por referencia trataría al mismo producto como si fueran dos.
        var currentByProduct = currentMovements.GroupBy(m => m.Product.Id).ToDictionary(g => g.Key, g => g.Sum(m => m.Quantity));
        var previousByProduct = previousMovements.GroupBy(m => m.Product.Id).ToDictionary(g => g.Key, g => g.Sum(m => m.Quantity));
        var productNames = currentMovements.Concat(previousMovements)
            .GroupBy(m => m.Product.Id)
            .ToDictionary(g => g.Key, g => g.First().Product.Name);

        // Unión de productos con actividad en cualquiera de los dos períodos —
        // así un producto que dejó de consumirse también aparece (con 0 actual).
        var allProductIds = currentByProduct.Keys.Union(previousByProduct.Keys);

        var variations = new List<ProductVariationDto>();
        foreach (var productId in allProductIds)
        {
            var currentValue = currentByProduct.GetValueOrDefault(productId, 0m);
            var previousValue = previousByProduct.GetValueOrDefault(productId, 0m);

            var (percentage, trend) = CalculateVariation(currentValue, previousValue);
            variations.Add(new ProductVariationDto(productNames[productId], currentValue, previousValue, percentage, trend));
        }

        return variations
            .OrderByDescending(v => v.PercentageChange ?? decimal.MinValue)
            .ToList();
    }

    public async Task<IReadOnlyList<NearDepletionDto>> GetNearDepletionAsync(
        int maxDaysRemaining, CancellationToken cancellationToken = default)
    {
        var products = await _products.SearchAsync(searchText: null, categoryId: null, includeInactive: false, cancellationToken);
        var results = new List<NearDepletionDto>();

        foreach (var product in products.Where(p => p.ProductType == ProductType.Consumible))
        {
            var prediction = await _predictionService.PredictAsync(product.Id, periodDays: 30, cancellationToken);

            if (!prediction.IsSuccess || !prediction.Value.HasSufficientData || prediction.Value.EstimatedDaysRemaining is null)
            {
                continue; // Sin datos suficientes: nunca se inventa una predicción (mismo principio de la Fase 10).
            }

            if (prediction.Value.EstimatedDaysRemaining.Value > maxDaysRemaining)
            {
                continue;
            }

            var currentStock = await _stockCalculator.GetCurrentStockAsync(product.Id, cancellationToken);

            results.Add(new NearDepletionDto(
                product.Name,
                currentStock,
                product.BaseUnit.Abbreviation,
                prediction.Value.EstimatedDaysRemaining.Value,
                prediction.Value.EstimatedDepletionDate!.Value));
        }

        return results.OrderBy(r => r.EstimatedDaysRemaining).ToList();
    }

    public async Task<IReadOnlyList<PurchaseDto>> GetPurchasesAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var purchases = await _purchases.GetInRangeAsync(from, to, cancellationToken);

        return purchases.Select(p => new PurchaseDto(
            p.Id,
            p.Date,
            p.Supplier.Name,
            p.InvoiceNumber,
            p.ResponsiblePerson is null ? null : $"{p.ResponsiblePerson.FirstName} {p.ResponsiblePerson.LastName}",
            p.TotalAmount,
            p.Lines.Select(l => new PurchaseLineDto(
                l.ProductId,
                l.Product.Name,
                l.Quantity,
                l.Unit.Abbreviation,
                l.UnitPrice,
                l.LineTotal)).ToList())).ToList();
    }

    public async Task<SpendSummaryDto> GetSpendSummaryAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var purchases = await _purchases.GetInRangeAsync(from, to, cancellationToken);

        var byCategory = purchases
            .SelectMany(p => p.Lines)
            .GroupBy(l => l.Product.Category.Name)
            .Select(g => new CategorySpendDto(g.Key, g.Sum(l => l.LineTotal)))
            .OrderByDescending(c => c.TotalAmount)
            .ToList();

        var total = purchases.Sum(p => p.TotalAmount);

        return new SpendSummaryDto(total, byCategory);
    }

    /// <summary>Misma fórmula y mismos casos borde que ComparisonService (Fase 9) — ver esa clase para la justificación completa.</summary>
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
}