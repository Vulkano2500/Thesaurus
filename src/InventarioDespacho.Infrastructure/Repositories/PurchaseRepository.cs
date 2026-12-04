using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class PurchaseRepository : GenericRepository<Purchase>, IPurchaseRepository
{
    public PurchaseRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Purchase>> GetRecentAsync(int count, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(p => p.Supplier)
            .Include(p => p.ResponsiblePerson)
            .Include(p => p.Lines).ThenInclude(l => l.Product)
            .Include(p => p.Lines).ThenInclude(l => l.Unit)
            .OrderByDescending(p => p.Date)
            .ThenByDescending(p => p.Id)
            .Take(count)
            .ToListAsync(cancellationToken);

    public async Task<decimal> GetTotalAmountInRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await DbSet
            .Where(p => p.Date >= from && p.Date <= to)
            .SumAsync(p => (decimal?)p.TotalAmount, cancellationToken) ?? 0m;

    public async Task<IReadOnlyList<Purchase>> GetInRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(p => p.Supplier)
            .Include(p => p.ResponsiblePerson)
            .Include(p => p.Lines).ThenInclude(l => l.Product).ThenInclude(pr => pr.Category)
            .Include(p => p.Lines).ThenInclude(l => l.Unit)
            .Where(p => p.Date >= from && p.Date <= to)
            .OrderByDescending(p => p.Date)
            .ToListAsync(cancellationToken);
}
