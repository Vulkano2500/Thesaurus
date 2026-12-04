namespace InventarioDespacho.Application.DTOs;

/// <summary>
/// Período a comparar (sección 14 del documento de arquitectura). Se implementa
/// como ventanas móviles de igual longitud (1/7/30/365 días terminando hoy),
/// no como meses/años de calendario — así el período "actual" y el "anterior"
/// siempre tienen la misma cantidad de días y la comparación es justa, incluso
/// a mitad de un mes o de un año. Es una simplificación explícita frente al
/// ejemplo del documento (que compara meses de calendario completos).
/// </summary>
public enum ComparisonPeriod
{
    Day,
    Week,
    Month,
    Year
}

/// <summary>Resultado de comparar el consumo de un producto entre el período actual y el anterior.</summary>
public record PeriodComparisonDto(
    string ProductName,
    string UnitAbbreviation,
    ComparisonPeriod Period,
    DateTime CurrentFrom,
    DateTime CurrentTo,
    DateTime PreviousFrom,
    DateTime PreviousTo,
    decimal CurrentValue,
    decimal PreviousValue,
    decimal? PercentageChange,
    string Trend);
