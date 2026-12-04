using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface IPredictionService
{
    /// <summary>
    /// Predice el agotamiento de un producto usando el consumo de los últimos
    /// <paramref name="periodDays"/> días (período configurable, sección 15).
    /// Falla con un mensaje comprensible si el producto no existe o es
    /// Reutilizable (a los reutilizables no se les mide consumo — sección 7).
    /// </summary>
    Task<Result<PredictionResultDto>> PredictAsync(int productId, int periodDays = 30, CancellationToken cancellationToken = default);
}
