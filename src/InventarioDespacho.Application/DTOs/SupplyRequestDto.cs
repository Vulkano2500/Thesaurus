using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Application.DTOs;

/// <summary>DTO de lectura: usado tanto por la vista de escritorio como por las páginas del portal.</summary>
public record SupplyRequestDto(
    int Id,
    string RequestedByName,
    int? ProductId,
    string? ProductName,
    string Description,
    decimal Quantity,
    string? UnitAbbreviation,
    SupplyRequestStatus Status,
    DateTime RequestedAt,
    DateTime? ReviewedAt,
    string? ReviewNotes,
    string TrackingCode);

/// <summary>
/// Formulario de creación desde el portal (página "/solicitar"). Sin Id: una
/// solicitud siempre se crea, nunca se edita desde el lado del solicitante —
/// el único "cambio" posible sobre una ya creada es la revisión que hace
/// alguien desde la app de escritorio (ApproveAsync/RejectAsync).
/// </summary>
public record SupplyRequestFormDto(
    string RequestedByName,
    int? ProductId,
    string Description,
    decimal Quantity);

/// <summary>Confirmación devuelta tras crear una solicitud, con el código para hacer seguimiento.</summary>
public record SupplyRequestResultDto(int Id, string TrackingCode);