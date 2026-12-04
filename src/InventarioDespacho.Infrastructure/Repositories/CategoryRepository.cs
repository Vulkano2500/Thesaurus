using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
{
    public CategoryRepository(AppDbContext context) : base(context)
    {
    }

    public override Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        DbSet.Include(c => c.ParentCategory)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Category>> GetActiveAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Include(c => c.ParentCategory)
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default) =>
        await DbSet.AnyAsync(
            c => c.IsActive && c.Name.ToLower() == name.ToLower() && c.Id != (excludeId ?? 0),
            cancellationToken);

    public async Task<bool> HasActiveSubCategoriesAsync(int categoryId, CancellationToken cancellationToken = default) =>
        await DbSet.AnyAsync(c => c.ParentCategoryId == categoryId && c.IsActive, cancellationToken);

    public async Task<bool> HasActiveProductsAsync(int categoryId, CancellationToken cancellationToken = default) =>
        await Context.Products.AnyAsync(p => p.CategoryId == categoryId && p.IsActive, cancellationToken);
}
