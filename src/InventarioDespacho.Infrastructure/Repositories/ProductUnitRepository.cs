using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class ProductUnitRepository : GenericRepository<ProductUnit>, IProductUnitRepository
{
    public ProductUnitRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ProductUnit>> GetActiveAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Where(u => u.IsActive).OrderBy(u => u.Name).ToListAsync(cancellationToken);
}
