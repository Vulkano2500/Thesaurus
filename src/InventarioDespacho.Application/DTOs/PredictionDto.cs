namespace InventarioDespacho.Application.DTOs;

/// <summary>
/// Resultado de la predicción de agotamiento de un producto (sección 15 del
/// documento de arquitectura). Cuando <see cref="HasSufficientData"/> es false,
/// todos los campos numéricos quedan en null — nunca se muestra un número
/// calculado a partir de datos insuficientes, tal como exige el documento
/// ("no inventar predicciones").
/// </summary>
public record PredictionResultDto(
    int ProductId,
    string ProductName,
    string UnitAbbreviation,
    int PeriodDays,
    bool HasSufficientData,
    string? InsufficientDataMessage,
    decimal CurrentStock,
    decimal? AverageDailyConsumption,
    string? Trend,
    int? EstimatedDaysRemaining,
    DateTime? EstimatedDepletionDate);
