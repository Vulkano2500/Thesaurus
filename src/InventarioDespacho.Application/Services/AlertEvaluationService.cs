using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Evalúa el estado de stock de un producto tras un movimiento y crea o resuelve
/// alertas de StockBajo/Agotado (sección 16 del documento de arquitectura).
/// No llama a IUnitOfWork.SaveChangesAsync: queda a cargo de quien orquesta la
/// operación completa (InventoryMovementService), para que el movimiento y sus
/// alertas se confirmen en una sola transacción.
///
/// Nota de alcance: ProximoAgotamiento requiere el motor de predicción de la
/// Fase 10 y ConsumoAnormal/SinMovimiento requieren historial de consumo de la
/// Fase 5 en adelante — ninguno de los dos se implementa todavía.
/// </summary>
public class AlertEvaluationService
{
    private readonly IAlertLogRepository _alerts;

    public AlertEvaluationService(IAlertLogRepository alerts)
    {
        _alerts = alerts;
    }

    public async Task EvaluateStockAlertsAsync(Product product, decimal currentStock, CancellationToken cancellationToken = default)
    {
        var targetType = currentStock <= 0
            ? AlertType.Agotado
            : currentStock <= product.MinStock
                ? AlertType.StockBajo
                : (AlertType?)null;

        var activeAlerts = await _alerts.GetActiveForProductAsync(product.Id, cancellationToken);

        // Resuelve automáticamente cualquier alerta de stock que ya no aplique
        // (ej. el stock volvió a subir por encima del mínimo tras una entrada).
        foreach (var alert in activeAlerts)
        {
            var isStockAlert = alert.AlertType is AlertType.StockBajo or AlertType.Agotado;
            if (isStockAlert && alert.AlertType != targetType)
            {
                alert.IsDismissed = true;
                alert.DismissedAt = DateTime.Now;
                _alerts.Update(alert);
            }
        }

        if (targetType is null)
        {
            return;
        }

        var alreadyActive = activeAlerts.Any(a => a.AlertType == targetType);
        if (alreadyActive)
        {
            return;
        }

        var message = targetType == AlertType.Agotado
            ? $"{product.Name} está agotado (stock actual: {currentStock:0.############################} {product.BaseUnit?.Abbreviation}.)."
            : $"{product.Name} tiene stock bajo: {currentStock:0.############################} {product.BaseUnit?.Abbreviation} (mínimo configurado: {product.MinStock:0.############################}).";

        var newAlert = new AlertLog
        {
            ProductId = product.Id,
            AlertType = targetType.Value,
            Message = message,
            GeneratedAt = DateTime.Now
        };

        await _alerts.AddAsync(newAlert, cancellationToken);
    }
}
