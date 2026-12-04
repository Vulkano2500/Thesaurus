using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class ProductRepository : GenericRepository<Product>, IProductRepository
{
    public ProductRepository(AppDbContext context) : base(context)
    {
    }

    public override Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        GetByIdWithDetailsAsync(id, cancellationToken);

    public Task<Product?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default) =>
        DbSet.Include(p => p.Category)
            .Include(p => p.BaseUnit)
            .Include(p => p.PresentationUnit)
            .Include(p => p.PreferredSupplier)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Product>> SearchAsync(
        string? searchText, int? categoryId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(p => p.Category)
            .Include(p => p.BaseUnit)
            .Include(p => p.PresentationUnit)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        if (categoryId is not null)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var text = searchText.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(text) ||
                p.Sku.ToLower().Contains(text) ||
                (p.Brand != null && p.Brand.ToLower().Contains(text)));
        }

        return await query.OrderBy(p => p.Name).ToListAsync(cancellationToken);
    }

    public async Task<bool> SkuExistsAsync(string sku, int? excludeId = null, CancellationToken cancellationToken = default) =>
        await DbSet.AnyAsync(
            p => p.IsActive && p.Sku.ToLower() == sku.ToLower() && p.Id != (excludeId ?? 0),
            cancellationToken);

    public async Task<int> CountBySkuPrefixAsync(string prefix, CancellationToken cancellationToken = default) =>
        await DbSet.CountAsync(p => p.IsActive && p.Sku.StartsWith(prefix), cancellationToken);

    public async Task<bool> HasBusinessHistoryAsync(int productId, CancellationToken cancellationToken = default) =>
        await Context.InventoryMovements.AnyAsync(m => m.ProductId == productId, cancellationToken)
        || await Context.PurchaseLines.AnyAsync(l => l.ProductId == productId, cancellationToken)
        || await Context.SupplyRequests.AnyAsync(r => r.ProductId == productId, cancellationToken)
        || await Context.AssetUnits.AnyAsync(a => a.ProductId == productId, cancellationToken);
}
