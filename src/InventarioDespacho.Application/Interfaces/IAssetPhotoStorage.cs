namespace InventarioDespacho.Application.Interfaces;

/// <summary>
/// Guarda/lee los archivos de fotos de estado de <see cref="Domain.Entities.AssetUnit"/>
/// en disco (Feature 2 del documento de código de barras/fotos/asignación). Vive
/// como interfaz en Application e implementación en Infrastructure — mismo
/// patrón que <see cref="IBackupService"/>: toca el sistema de archivos
/// directamente, algo que el resto de Application no hace.
/// </summary>
public interface IAssetPhotoStorage
{
    /// <summary>
    /// Copia el archivo de origen a la carpeta de fotos de la unidad y devuelve
    /// la ruta RELATIVA a guardar en <see cref="Domain.Entities.AssetUnitPhoto.FilePath"/>
    /// (nunca la ruta absoluta — ver comentario en esa entidad).
    /// </summary>
    Task<string> SaveAsync(int assetUnitId, string sourceFilePath, CancellationToken cancellationToken = default);

    /// <summary>Ruta absoluta en disco a partir de la ruta relativa guardada en FilePath — para que la UI pueda cargar la imagen.</summary>
    string GetFullPath(string relativeFilePath);

    /// <summary>Borra el archivo físico. No falla si ya no existe (ej. borrado manual por fuera de la app).</summary>
    void Delete(string relativeFilePath);
}
