using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

/// <summary>
/// No hereda de <see cref="GenericRepository{T}"/> (a diferencia de
/// CategoryRepository, ProductRepository, etc.): esa base requiere
/// <c>T : IEntity</c> (un Id int), y AppSetting usa Key (string) como clave
/// primaria — ver el comentario en la propia entidad.
/// </summary>
public class AppSettingRepository : IAppSettingRepository
{
    private readonly AppDbContext _context;

    public AppSettingRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default)
    {
        var setting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        return setting?.Value;
    }

    public async Task SetValueAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        var setting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);

        if (setting is null)
        {
            await _context.AppSettings.AddAsync(new AppSetting { Key = key, Value = value }, cancellationToken);
        }
        else
        {
            setting.Value = value;
        }

        // Sin SaveChangesAsync acá a propósito: sigue la misma convención que el
        // resto de los repositorios (Update/Remove/AddAsync no guardan por su
        // cuenta) — el Service llama a IUnitOfWork.SaveChangesAsync una sola vez.
    }
}
