using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface IConsumptionService
{
    /// <summary>
    /// Registra todas las líneas del formulario en una sola transacción (todo o
    /// nada): si el stock de cualquier producto es insuficiente, no se guarda
    /// ningún movimiento (sección 9 del documento de arquitectura).
    /// </summary>
    Task<Result<ConsumptionResultDto>> RegisterAsync(ConsumptionFormDto form, CancellationToken cancellationToken = default);
}
