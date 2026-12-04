using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Application.DTOs;

/// <summary>DTO de lectura para el historial de movimientos de un producto.</summary>
public record MovementDto(
    int Id,
    MovementType MovementType,
    decimal Quantity,
    string UnitAbbreviation,
    DateTime Date,
    string? ResponsiblePersonName,
    string? Reason,
    string? Notes);

/// <summary>
/// DTO de escritura para registrar un movimiento manual (Entrada, Pérdida, Ajuste,
/// Devolución, Descarte). El Consumo tiene su propio flujo multi-producto en la
/// Fase 5 y no se registra con este formulario. La unidad no se pide: se fuerza
/// siempre a la unidad base del producto (decisión #5 del documento de arquitectura).
/// </summary>
public record MovementFormDto(
    int ProductId,
    MovementType MovementType,
    decimal Quantity,
    DateTime Date,
    int? ResponsiblePersonId,
    string? Reason,
    string? Notes);

/// <summary>Fila de la vista de Inventario: stock actual de un producto frente a sus umbrales.</summary>
public record ProductStockDto(
    int ProductId,
    string Sku,
    string Name,
    string CategoryName,
    string UnitAbbreviation,
    ProductType ProductType,
    decimal CurrentStock,
    decimal MinStock,
    decimal RecommendedStock,
    decimal MaxStock,
    StockStatus Status,
    // Igual que en ProductDto — ver ese comentario. Así el detalle de
    // Inventario puede mostrar, por ejemplo, "7 (500 g c/u)" en vez de un
    // número de stock pelado.
    decimal? PresentationSize,
    string? PresentationUnitAbbreviation);
