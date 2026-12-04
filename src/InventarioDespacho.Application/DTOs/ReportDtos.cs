using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Application.DTOs;

/// <summary>Fila del reporte de historial de movimientos, con todos los filtros de la sección 18 ya aplicados.</summary>
public record MovementHistoryDto(
    DateTime Date,
    string ProductName,
    string CategoryName,
    MovementType MovementType,
    decimal Quantity,
    string UnitAbbreviation,
    string? ResponsiblePersonName,
    string? Reason,
    string? Notes);

/// <summary>
/// Variación de consumo de un producto entre el rango consultado y el rango
/// anterior de igual longitud — usado para "productos con mayor aumento" y
/// "productos con mayor disminución" (sección 18). Mismo cálculo que la Fase 9,
/// aplicado a todos los productos a la vez en vez de a uno solo.
/// </summary>
public record ProductVariationDto(
    string ProductName,
    decimal CurrentValue,
    decimal PreviousValue,
    decimal? PercentageChange,
    string Trend);

/// <summary>Producto cuya predicción de agotamiento (Fase 10) cae dentro del umbral de días consultado.</summary>
public record NearDepletionDto(
    string ProductName,
    decimal CurrentStock,
    string UnitAbbreviation,
    int EstimatedDaysRemaining,
    DateTime EstimatedDepletionDate);

/// <summary>Gasto total del período, desglosado por categoría (sí es válido sumar: siempre es dinero).</summary>
public record CategorySpendDto(string CategoryName, decimal TotalAmount);

public record SpendSummaryDto(decimal TotalAmount, IReadOnlyList<CategorySpendDto> ByCategory);
