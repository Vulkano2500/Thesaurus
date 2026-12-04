using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface IPurchaseService
{
    /// <summary>Registra una compra completa: la compra, sus líneas, los movimientos de Entrada y el historial de precios, todo en una sola transacción.</summary>
    Task<Result<PurchaseDto>> RegisterAsync(PurchaseFormDto form, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PurchaseDto>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default);
}
