using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class InventoryMovementRepository : GenericRepository<InventoryMovement>, IInventoryMovementRepository
{
    public InventoryMovementRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<InventoryMovement>> GetRecentByProductAsync(
        int productId, int count, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(m => m.Unit)
            .Include(m => m.ResponsiblePerson)
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.Date)
            .ThenByDescending(m => m.Id)
            .Take(count)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryMovement>> GetConsumptionByPersonAsync(
        int personId, DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(m => m.Product).ThenInclude(p => p.Category)
            .Include(m => m.Unit)
            .Where(m => m.MovementType == MovementType.Consumo
                        && m.ResponsiblePersonId == personId
                        && m.Date >= from && m.Date <= to)
            .OrderByDescending(m => m.Date)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryMovement>> GetConsumptionInRangeAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(m => m.ResponsiblePerson)
            .Include(m => m.Product).ThenInclude(p => p.Category)
            .Include(m => m.Unit)
            .Where(m => m.MovementType == MovementType.Consumo && m.Date >= from && m.Date <= to)
            .ToListAsync(cancellationToken);

    public async Task<decimal> GetConsumptionQuantityAsync(
        int productId, DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await DbSet
            .Where(m => m.ProductId == productId && m.MovementType == MovementType.Consumo && m.Date >= from && m.Date <= to)
            .SumAsync(m => (decimal?)m.Quantity, cancellationToken) ?? 0m;

    public async Task<IReadOnlyList<InventoryMovement>> GetConsumptionByProductAsync(
        int productId, DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await DbSet
            .Where(m => m.ProductId == productId && m.MovementType == MovementType.Consumo && m.Date >= from && m.Date <= to)
            .OrderBy(m => m.Date)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryMovement>> GetHistoryAsync(
        DateTime? from, DateTime? to, int? categoryId, int? productId, int? personId, MovementType? movementType,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(m => m.Product).ThenInclude(p => p.Category)
            .Include(m => m.Unit)
            .Include(m => m.ResponsiblePerson)
            .AsQueryable();

        if (from is not null)
        {
            query = query.Where(m => m.Date >= from.Value);
        }

        if (to is not null)
        {
            query = query.Where(m => m.Date <= to.Value);
        }

        if (categoryId is not null)
        {
            query = query.Where(m => m.Product.CategoryId == categoryId.Value);
        }

        if (productId is not null)
        {
            query = query.Where(m => m.ProductId == productId.Value);
        }

        if (personId is not null)
        {
            query = query.Where(m => m.ResponsiblePersonId == personId.Value);
        }

        if (movementType is not null)
        {
            query = query.Where(m => m.MovementType == movementType.Value);
        }

        return await query
            .OrderByDescending(m => m.Date)
            .ThenByDescending(m => m.Id)
            .ToListAsync(cancellationToken);
    }
}
