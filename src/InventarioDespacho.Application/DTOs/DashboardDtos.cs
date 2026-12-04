namespace InventarioDespacho.Application.DTOs;

/// <summary>
/// Tarjetas estadísticas del Dashboard (sección 13). El consumo de día/semana/mes
/// se cuenta por número de movimientos, no por cantidad total — mismo criterio
/// que la comparativa entre personas (Fase 6): sumar cantidades de productos con
/// unidades distintas no produce un número con sentido. El gasto del mes sí se
/// suma en dinero, porque siempre está en la misma moneda.
/// </summary>
public record DashboardSummaryDto(
    int TotalProducts,
    int NormalStockCount,
    int LowStockCount,
    int OutOfStockCount,
    int ConsumptionMovementsToday,
    int ConsumptionMovementsWeek,
    int ConsumptionMovementsMonth,
    decimal PurchaseSpendMonth);

public record CategoryConsumptionDto(string CategoryName, int MovementCount);

public record DailyConsumptionDto(DateTime Date, int MovementCount);

public record TopProductDto(string ProductName, int MovementCount);

public record MonthlyConsumptionDto(int Year, int Month, string MonthLabel, int MovementCount);
