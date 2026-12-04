using InventarioDespacho.Domain.Entities;

namespace InventarioDespacho.Domain.Interfaces;

public interface ISupplierRepository : IRepository<Supplier>
{
    Task<IReadOnlyList<Supplier>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Supplier>> GetAllOrderedAsync(CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);
}
