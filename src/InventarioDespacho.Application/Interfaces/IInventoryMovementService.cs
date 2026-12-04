using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface IStockQueryService
{
    Task<IReadOnlyList<ProductStockDto>> GetOverviewAsync(
        string? searchText, int? categoryId, CancellationToken cancellationToken = default);
}

public interface IInventoryMovementService
{
    Task<Result<MovementDto>> RegisterAsync(MovementFormDto form, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MovementDto>> GetRecentAsync(int productId, int count = 20, CancellationToken cancellationToken = default);
}
