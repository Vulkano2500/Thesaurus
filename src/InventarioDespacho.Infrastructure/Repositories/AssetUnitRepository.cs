using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class AssetUnitRepository : GenericRepository<AssetUnit>, IAssetUnitRepository
{
    private const string SequentialCodePrefix = "AST-";

    public AssetUnitRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<AssetUnit>> GetByProductAsync(int productId, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(a => a.AssignedPerson)
            .Include(a => a.Photos)
            .Where(a => a.ProductId == productId)
            .OrderBy(a => a.AssetCode)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssetUnit>> GetAssignedToPersonAsync(int personId, CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(a => a.Product)
            .Include(a => a.AssignedPerson)
            .Include(a => a.Photos)
            .Where(a => a.AssignedPersonId == personId && a.Status == AssetStatus.EnUso)
            .OrderBy(a => a.Product.Name)
                .ThenBy(a => a.AssetCode)
            .ToListAsync(cancellationToken);

    public Task<AssetUnit?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default) =>
        DbSet
            .Include(a => a.Product)
            .Include(a => a.AssignedPerson)
            .Include(a => a.Photos)
            .Include(a => a.AssignmentLogs)
                .ThenInclude(l => l.Person)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public Task<AssetUnit?> GetByAssetCodeWithDetailsAsync(string assetCode, CancellationToken cancellationToken = default) =>
        DbSet
            .Include(a => a.Product)
            .Include(a => a.AssignedPerson)
            .Include(a => a.Photos)
            .Include(a => a.AssignmentLogs)
                .ThenInclude(l => l.Person)
            .FirstOrDefaultAsync(a => a.AssetCode == assetCode, cancellationToken);

    public Task<bool> AssetCodeExistsAsync(string assetCode, int? excludeId = null, CancellationToken cancellationToken = default) =>
        DbSet.AnyAsync(a => a.AssetCode == assetCode && a.Id != (excludeId ?? 0), cancellationToken);

    public async Task<int> GetMaxSequentialCodeAsync(CancellationToken cancellationToken = default)
    {
        // Solo mira códigos con el prefijo esperado y sufijo numérico: un
        // AssetCode ingresado a mano con otro formato (ej. un código de barras
        // heredado de un sistema anterior) no debe romper ni desviar la
        // secuencia automática.
        var codes = await DbSet
            .Where(a => a.AssetCode.StartsWith(SequentialCodePrefix))
            .Select(a => a.AssetCode)
            .ToListAsync(cancellationToken);

        var max = 0;
        foreach (var code in codes)
        {
            var suffix = code[SequentialCodePrefix.Length..];
            if (int.TryParse(suffix, out var number) && number > max)
            {
                max = number;
            }
        }

        return max;
    }

    public Task<AssetUnitPhoto?> GetPhotoByIdAsync(int photoId, CancellationToken cancellationToken = default) =>
        Context.Set<AssetUnitPhoto>().FirstOrDefaultAsync(p => p.Id == photoId, cancellationToken);

    public void RemovePhoto(AssetUnitPhoto photo) => Context.Set<AssetUnitPhoto>().Remove(photo);

    public void DetachCustodyGraph(int assetUnitId)
    {
        var autoDetect = Context.ChangeTracker.AutoDetectChangesEnabled;
        try
        {
            Context.ChangeTracker.AutoDetectChangesEnabled = false;
            foreach (var entry in Context.ChangeTracker.Entries<AssetUnitPhoto>().Where(e => e.Entity.AssetUnitId == assetUnitId).ToList())
                entry.State = EntityState.Detached;
            foreach (var entry in Context.ChangeTracker.Entries<AssetAssignmentLog>().Where(e => e.Entity.AssetUnitId == assetUnitId).ToList())
                entry.State = EntityState.Detached;
            foreach (var entry in Context.ChangeTracker.Entries<AssetUnit>().Where(e => e.Entity.Id == assetUnitId).ToList())
                entry.State = EntityState.Detached;
        }
        finally { Context.ChangeTracker.AutoDetectChangesEnabled = autoDetect; }
    }
}
