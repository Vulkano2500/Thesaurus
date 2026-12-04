namespace InventarioDespacho.Application.DTOs;

/// <summary>Una línea del formulario de compra: producto, cantidad y precio unitario.</summary>
public record PurchaseLineFormDto(int ProductId, decimal Quantity, decimal UnitPrice);

/// <summary>
/// Formulario de registro de compra (sección 11 del documento de arquitectura).
/// Cada línea genera automáticamente un InventoryMovement de tipo Entrada y
/// actualiza el precio actual + historial de precios del producto.
/// </summary>
public record PurchaseFormDto(
    int SupplierId,
    DateTime Date,
    string? InvoiceNumber,
    int? ResponsiblePersonId,
    string? Notes,
    IReadOnlyList<PurchaseLineFormDto> Lines);

public record PurchaseLineDto(
    int ProductId,
    string ProductName,
    decimal Quantity,
    string UnitAbbreviation,
    decimal UnitPrice,
    decimal LineTotal);

public record PurchaseDto(
    int Id,
    DateTime Date,
    string SupplierName,
    string? InvoiceNumber,
    string? ResponsiblePersonName,
    decimal TotalAmount,
    IReadOnlyList<PurchaseLineDto> Lines);
