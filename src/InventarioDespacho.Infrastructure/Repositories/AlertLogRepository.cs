using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class AlertLogRepository : GenericRepository<AlertLog>, IAlertLogRepository
{
    public AlertLogRepository(AppDbContext context) : base(context)
    {
    }

    public Task<AlertLog?> GetActiveAsync(int productId, AlertType alertType, CancellationToken cancellationToken = default) =>
        DbSet.FirstOrDefaultAsync(
            a => a.ProductId == productId && a.AlertType == alertType && !a.IsDismissed,
            cancellationToken);

    public async Task<IReadOnlyList<AlertLog>> GetActiveForProductAsync(int productId, CancellationToken cancellationToken = default) =>
        await DbSet.Where(a => a.ProductId == productId && !a.IsDismissed).ToListAsync(cancellationToken);
}
