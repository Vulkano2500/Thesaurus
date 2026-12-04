using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa la sección 15 del documento de arquitectura. El principio rector,
/// citado textualmente en el documento, es "no inventar predicciones": ante
/// cualquier duda razonable sobre si el historial alcanza, se prefiere devolver
/// <see cref="PredictionResultDto.HasSufficientData"/> = false antes que mostrar
/// un número que parezca confiable sin serlo.
/// </summary>
public class PredictionService : IPredictionService
{
    /// <summary>
    /// Mínimo de días DISTINTOS con consumo registrado dentro del período para
    /// considerar que hay base suficiente. El documento pide explícitamente "no
    /// depender exclusivamente del consumo de un único día"; se eligió 3 como
    /// umbral razonable (ni tan laxo como 1, ni tan estricto como para bloquear
    /// predicciones tempranas en un despacho recién cargado). Es una constante
    /// hoy; la sección 24 (Configuración) la puede convertir en un AppSetting
    /// editable más adelante si hace falta ajustarla.
    /// </summary>
    private const int MinimumDistinctDaysWithConsumption = 3;

    private readonly IProductRepository _products;
    private readonly IInventoryMovementRepository _movements;
    private readonly IProductStockCalculator _stockCalculator;

    public PredictionService(IProductRepository products, IInventoryMovementRepository movements, IProductStockCalculator stockCalculator)
    {
        _products = products;
        _movements = movements;
        _stockCalculator = stockCalculator;
    }

    public async Task<Result<PredictionResultDto>> PredictAsync(int productId, int periodDays = 30, CancellationToken cancellationToken = default)
    {
        if (periodDays < 1)
        {
            return Result.Failure<PredictionResultDto>("El período de análisis debe ser de al menos 1 día.");
        }

        var product = await _products.GetByIdWithDetailsAsync(productId, cancellationToken);
        if (product is null)
        {
            return Result.Failure<PredictionResultDto>("El producto seleccionado ya no existe.");
        }

        if (product.ProductType == ProductType.Reutilizable)
        {
            return Result.Failure<PredictionResultDto>(
                $"\"{product.Name}\" es un producto reutilizable; no se le calculan predicciones de agotamiento, solo estado y disponibilidad (sección 7).");
        }

        var currentStock = await _stockCalculator.GetCurrentStockAsync(productId, cancellationToken);

        var to = DateTime.Today.AddDays(1).AddTicks(-1);
        var from = DateTime.Today.AddDays(-(periodDays - 1));
        var movements = await _movements.GetConsumptionByProductAsync(productId, from, to, cancellationToken);

        var distinctDaysWithConsumption = movements.Select(m => m.Date.Date).Distinct().Count();
        var totalConsumed = movements.Sum(m => m.Quantity);

        if (totalConsumed <= 0 || distinctDaysWithConsumption < MinimumDistinctDaysWithConsumption)
        {
            return Result.Success(new PredictionResultDto(
                product.Id,
                product.Name,
                product.BaseUnit.Abbreviation,
                periodDays,
                HasSufficientData: false,
                InsufficientDataMessage: "Datos insuficientes para realizar una predicción.",
                CurrentStock: currentStock,
                AverageDailyConsumption: null,
                Trend: null,
                EstimatedDaysRemaining: null,
                EstimatedDepletionDate: null));
        }

        // Promedio sobre el largo TOTAL del período (no solo los días con
        // movimiento): un producto que se consume cada 3 días igual tiene un
        // "promedio diario" real más bajo que uno consumido a diario, y ese es
        // justamente el número que hay que dividir contra el stock disponible.
        var averageDailyConsumption = totalConsumed / periodDays;

        var trend = CalculateTrend(movements, from, to);

        // Protección explícita contra división por cero (sección 15): aunque acá
        // ya no debería poder llegar un promedio de 0 (se filtró arriba), se dejó
        // esta guarda para no depender silenciosamente de ese orden de chequeos.
        int? estimatedDaysRemaining = null;
        DateTime? estimatedDepletionDate = null;
        if (averageDailyConsumption > 0)
        {
            var rawDaysRemaining = (double)(currentStock / averageDailyConsumption);
            estimatedDaysRemaining = (int)Math.Ceiling(Math.Max(0, rawDaysRemaining));
            estimatedDepletionDate = DateTime.Today.AddDays(estimatedDaysRemaining.Value);
        }

        return Result.Success(new PredictionResultDto(
            product.Id,
            product.Name,
            product.BaseUnit.Abbreviation,
            periodDays,
            HasSufficientData: true,
            InsufficientDataMessage: null,
            CurrentStock: currentStock,
            AverageDailyConsumption: averageDailyConsumption,
            Trend: trend,
            EstimatedDaysRemaining: estimatedDaysRemaining,
            EstimatedDepletionDate: estimatedDepletionDate));
    }

    /// <summary>
    /// Tendencia simple: compara el consumo de la primera mitad del período
    /// contra la segunda mitad. Una diferencia de más del 15% en cualquier
    /// dirección se etiqueta como creciente/decreciente; por debajo de eso,
    /// "Estable". El umbral es una simplificación deliberada — no hay una
    /// definición estadística única de "tendencia" en el documento de
    /// arquitectura, así que se optó por algo simple y explicable en vez de un
    /// modelo de regresión que sería difícil de justificar con tan poco historial.
    /// </summary>
    private static string CalculateTrend(IReadOnlyList<Domain.Entities.InventoryMovement> movements, DateTime from, DateTime to)
    {
        var midpoint = from.AddDays((to - from).TotalDays / 2);

        var firstHalf = movements.Where(m => m.Date < midpoint).Sum(m => m.Quantity);
        var secondHalf = movements.Where(m => m.Date >= midpoint).Sum(m => m.Quantity);

        if (firstHalf == 0)
        {
            return secondHalf > 0 ? "Creciente" : "Estable";
        }

        var change = (secondHalf - firstHalf) / firstHalf;

        return change switch
        {
            > 0.15m => "Creciente",
            < -0.15m => "Decreciente",
            _ => "Estable"
        };
    }
}
