using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class SupplierRepository : GenericRepository<Supplier>, ISupplierRepository
{
    public SupplierRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Supplier>> GetActiveAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Supplier>> GetAllOrderedAsync(CancellationToken cancellationToken = default) =>
        await DbSet.OrderBy(s => s.Name).ToListAsync(cancellationToken);

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default) =>
        await DbSet.AnyAsync(
            s => s.IsActive && s.Name.ToLower() == name.ToLower() && s.Id != (excludeId ?? 0),
            cancellationToken);
}
