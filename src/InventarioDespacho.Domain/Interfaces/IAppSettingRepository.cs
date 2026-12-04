namespace InventarioDespacho.Domain.Interfaces;

/// <summary>
/// AppSetting es clave-valor puro (la clave primaria es el propio Key), no
/// implementa <see cref="Common.IEntity"/> (que exige un Id int) — por eso
/// tiene su propia interfaz de repositorio en vez de heredar de
/// <see cref="IRepository{T}"/> como el resto de las entidades.
/// </summary>
public interface IAppSettingRepository
{
    /// <summary>Null si la clave todavía no se guardó nunca.</summary>
    Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Crea la clave si no existe, o actualiza su valor si ya existía (upsert).</summary>
    Task SetValueAsync(string key, string value, CancellationToken cancellationToken = default);
}
