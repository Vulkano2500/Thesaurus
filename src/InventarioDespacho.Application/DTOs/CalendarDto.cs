namespace InventarioDespacho.Application.DTOs;

/// <summary>
/// Clasificación relativa del nivel de consumo de un día frente al promedio del
/// mes (sección 17: "días de mayor consumo, menor consumo, normales, sin
/// consumo"). Se calcula por NÚMERO DE MOVIMIENTOS, mismo criterio que el resto
/// de las vistas agregadas (Dashboard, comparación entre personas) — sumar
/// cantidades de productos con unidades distintas no da un número con sentido.
/// </summary>
public enum ConsumptionLevel
{
    SinConsumo,
    Bajo,
    Normal,
    Alto
}

/// <summary>
/// Resumen de consumo de un día del calendario. ByCategory cuenta movimientos
/// por categoría (mismo criterio que ConsumptionLevel); ByProduct sí suma
/// cantidades reales, porque cada entrada es un único producto con su propia
/// unidad — coherente con el ejemplo de la sección 17 ("Café: 350 g").
/// </summary>
public record CalendarDayDto(
    DateTime Date,
    int MovementCount,
    ConsumptionLevel Level,
    IReadOnlyList<CategoryConsumptionDto> ByCategory,
    IReadOnlyList<ProductConsumptionDto> ByProduct,
    IReadOnlyList<string> ProductsEstimatedToDeplete,
    IReadOnlyList<string> ProductsExpiring);

/// <summary>Un mes completo del calendario, día por día.</summary>
public record CalendarMonthDto(int Year, int Month, IReadOnlyList<CalendarDayDto> Days);
