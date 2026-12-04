using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class SupplyRequestRepository : GenericRepository<SupplyRequest>, ISupplyRequestRepository
{
    public SupplyRequestRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<SupplyRequest>> GetPendingAsync(CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(r => r.Product)
                .ThenInclude(p => p!.BaseUnit)
            .Where(r => r.Status == SupplyRequestStatus.Pendiente)
            .OrderBy(r => r.RequestedAt) // la más antigua primero: es la que lleva más tiempo esperando revisión.
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SupplyRequest>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(r => r.Product)
                .ThenInclude(p => p!.BaseUnit)
            .OrderByDescending(r => r.RequestedAt)
            .Take(count)
            .ToListAsync(cancellationToken);

    public Task<SupplyRequest?> GetByTrackingCodeAsync(string trackingCode, CancellationToken cancellationToken = default) =>
        DbSet.Include(r => r.Product)
                .ThenInclude(p => p!.BaseUnit)
            .FirstOrDefaultAsync(r => r.TrackingCode == trackingCode, cancellationToken);

    public Task<bool> TrackingCodeExistsAsync(string trackingCode, CancellationToken cancellationToken = default) =>
        DbSet.AnyAsync(r => r.TrackingCode == trackingCode, cancellationToken);

    public Task<SupplyRequest?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default) =>
        DbSet.Include(r => r.Product)
                .ThenInclude(p => p!.BaseUnit)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
}
