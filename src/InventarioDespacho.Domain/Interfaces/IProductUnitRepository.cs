using InventarioDespacho.Domain.Entities;

namespace InventarioDespacho.Domain.Interfaces;

public interface IProductUnitRepository : IRepository<ProductUnit>
{
    Task<IReadOnlyList<ProductUnit>> GetActiveAsync(CancellationToken cancellationToken = default);
}
