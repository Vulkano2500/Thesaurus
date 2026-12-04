namespace InventarioDespacho.Application.DTOs;

/// <summary>Una línea del formulario de consumo: un producto y la cantidad consumida.</summary>
public record ConsumptionLineFormDto(int ProductId, decimal Quantity);

/// <summary>
/// Formulario de registro de consumo multi-producto (sección 9 del documento de
/// arquitectura). Todas las líneas se registran en una sola transacción — si una
/// falla, no se guarda ninguna (decisión #2 de la sección 0: sin tabla de
/// encabezado, correlacionadas solo por BatchId).
/// </summary>
public record ConsumptionFormDto(
    int PersonId,
    DateTime Date,
    string? Notes,
    IReadOnlyList<ConsumptionLineFormDto> Lines);

/// <summary>Confirmación devuelta tras registrar un consumo, para el mensaje de éxito de la UI.</summary>
public record ConsumptionResultDto(
    Guid BatchId,
    string PersonName,
    int LineCount);
