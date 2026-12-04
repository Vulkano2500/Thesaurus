using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface ISettingsService
{
    /// <summary>
    /// Devuelve las preferencias guardadas, o los valores por defecto
    /// ("es" / "Light") si todavía no se guardó nada — ej. la primera vez que
    /// se abre la app.
    /// </summary>
    Task<UserPreferencesDto> GetPreferencesAsync(CancellationToken cancellationToken = default);

    Task<Result> SavePreferencesAsync(UserPreferencesDto preferences, CancellationToken cancellationToken = default);
}
