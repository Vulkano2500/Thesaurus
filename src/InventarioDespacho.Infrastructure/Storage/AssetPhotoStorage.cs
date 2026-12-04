using InventarioDespacho.Application.Interfaces;

namespace InventarioDespacho.Infrastructure.Storage;

/// <summary>
/// Ver <see cref="IAssetPhotoStorage"/> para el porqué de esta clase. Guarda en
/// <c>%AppData%\InventarioDespacho\asset-photos\{AssetUnitId}\</c>, análogo a
/// <see cref="Data.DatabasePathProvider"/> y a la carpeta de Backups de la Fase
/// 13 — todo lo que la app necesita para funcionar vive bajo la misma carpeta
/// de datos local, sobrevive a una reinstalación y es fácil de ubicar para un
/// backup manual del usuario si algún día quisiera respaldar las fotos aparte.
/// </summary>
public class AssetPhotoStorage : IAssetPhotoStorage
{
    public static string PhotosDirectory { get; } = Path.Combine(Data.DatabasePathProvider.DataDirectory, "asset-photos");

    public Task<string> SaveAsync(int assetUnitId, string sourceFilePath, CancellationToken cancellationToken = default)
    {
        var unitDirectory = Path.Combine(PhotosDirectory, assetUnitId.ToString());
        Directory.CreateDirectory(unitDirectory);

        // Nombre de archivo con timestamp (no el nombre original): si alguien
        // adjunta dos fotos llamadas "foto.jpg" desde el celular, la segunda no
        // debe pisar a la primera. Se conserva la extensión original para que
        // el visor de imágenes de Windows y los controles de WPF la reconozcan
        // correctamente.
        var extension = Path.GetExtension(sourceFilePath);
        var fileName = $"{DateTime.Now:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}{extension}";
        var destinationPath = Path.Combine(unitDirectory, fileName);

        File.Copy(sourceFilePath, destinationPath, overwrite: false);

        var relativePath = Path.Combine(assetUnitId.ToString(), fileName);
        return Task.FromResult(relativePath);
    }

    public string GetFullPath(string relativeFilePath) => Path.Combine(PhotosDirectory, relativeFilePath);

    public void Delete(string relativeFilePath)
    {
        var fullPath = GetFullPath(relativeFilePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
