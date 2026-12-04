namespace InventarioDespacho.Application.DTOs;

/// <summary>
/// Consumo total de un producto por una persona en el período consultado. La
/// cantidad se mantiene junto a su propia unidad — no se suma entre productos de
/// distinta unidad, ni siquiera dentro de la misma categoría, para no producir
/// totales sin sentido (ej. sumar gramos de café con litros de detergente).
/// </summary>
public record ProductConsumptionDto(
    int ProductId,
    string ProductName,
    string CategoryName,
    decimal TotalQuantity,
    string UnitAbbreviation,
    int MovementCount);

/// <summary>Reporte de consumo de una persona en un rango de fechas (sección 10 del documento de arquitectura).</summary>
public record PersonConsumptionReportDto(
    int PersonId,
    string PersonName,
    DateTime From,
    DateTime To,
    int TotalMovements,
    IReadOnlyList<ProductConsumptionDto> ByProduct);

/// <summary>
/// Fila del gráfico comparativo entre personas. Compara por número de
/// movimientos de consumo (no por cantidad total) porque las cantidades de
/// distintos productos no son comparables entre sí sin una unidad común.
/// </summary>
public record PersonComparisonDto(int PersonId, string PersonName, int MovementCount);
