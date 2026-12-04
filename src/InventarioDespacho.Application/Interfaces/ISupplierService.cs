using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface ISupplierService
{
    Task<IReadOnlyList<SupplierDto>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SupplierDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<SupplierDto>> CreateAsync(SupplierFormDto form, CancellationToken cancellationToken = default);
    Task<Result<SupplierDto>> UpdateAsync(SupplierFormDto form, CancellationToken cancellationToken = default);
    Task<Result> DeactivateAsync(int id, CancellationToken cancellationToken = default);
    Task<Result> ReactivateAsync(int id, CancellationToken cancellationToken = default);
}
