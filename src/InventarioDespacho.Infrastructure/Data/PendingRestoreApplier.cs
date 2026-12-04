using System.IO.Compression;
using InventarioDespacho.Infrastructure.Storage;

namespace InventarioDespacho.Infrastructure.Data;

/// <summary>
/// Completa una restauración de backup pedida en la sesión anterior (sección 23,
/// Fase 13). Restaurar en caliente no es seguro con EF Core + SQLite porque el
/// <see cref="AppDbContext"/> de la sesión actual todavía tiene el archivo
/// abierto (y las fotos podrían estar mostrándose en alguna pantalla), así que
/// <c>BackupService.RestoreBackupAsync</c> no toca inventario.db ni
/// asset-photos directamente: solo copia el backup elegido a un archivo
/// temporal (<see cref="PendingRestoreFilePath"/> + su extensión original,
/// .zip o el .db suelto de un backup viejo) y deja la restauración real para
/// el próximo arranque, cuando todavía no existe ninguna conexión abierta.
///
/// <see cref="ApplyIfPending"/> debe llamarse en <c>App.OnStartup</c> antes de
/// construir el <see cref="AppDbContext"/> (antes incluso de correr las
/// migraciones) — es la única ventana en la que reemplazar los archivos es
/// segura.
/// </summary>
public static class PendingRestoreApplier
{
    /// <summary>
    /// Ruta BASE del archivo pendiente, sin extensión — BackupService le agrega
    /// ".zip" o ".db" según el formato del backup elegido (ver
    /// BackupService.RestoreBackupAsync). ApplyIfPending prueba ambas.
    /// </summary>
    public static string PendingRestoreFilePath =>
        DatabasePathProvider.DatabaseFilePath + ".pending-restore";

    private const string DatabaseEntryName = "inventario.db";
    private const string PhotosEntryPrefix = "asset-photos/";

    /// <summary>
    /// Si hay una restauración pendiente, reemplaza inventario.db (y, si el
    /// backup es el formato nuevo con fotos, también asset-photos/ entero) por
    /// el backup marcado, y elimina el archivo temporal. No hace nada si no
    /// hay ninguna pendiente (caso normal, la gran mayoría de los arranques).
    /// </summary>
    public static void ApplyIfPending()
    {
        var zipPath = PendingRestoreFilePath + ".zip";
        var legacyDbPath = PendingRestoreFilePath + ".db";

        if (File.Exists(zipPath))
        {
            ApplyFromZip(zipPath);
            File.Delete(zipPath);
        }
        else if (File.Exists(legacyDbPath))
        {
            // Backup viejo, de antes de que los backups incluyeran fotos: solo
            // reemplaza la base, asset-photos queda exactamente como estaba
            // (no hay nada que restaurar ahí, ese backup nunca lo incluyó).
            File.Copy(legacyDbPath, DatabasePathProvider.DatabaseFilePath, overwrite: true);
            File.Delete(legacyDbPath);
        }
    }

    private static void ApplyFromZip(string zipPath)
    {
        using var zip = ZipFile.OpenRead(zipPath);

        var databaseEntry = zip.GetEntry(DatabaseEntryName)
            ?? throw new InvalidOperationException($"El backup no contiene \"{DatabaseEntryName}\" — no se puede restaurar.");
        databaseEntry.ExtractToFile(DatabasePathProvider.DatabaseFilePath, overwrite: true);

        // Restaurar significa volver exactamente al estado del backup, no
        // mezclarlo con lo que hay ahora — por eso se borra primero todo
        // asset-photos actual y se reconstruye solo con lo que trae el .zip
        // (igual que la base, que se reemplaza entera y no se "fusiona").
        if (Directory.Exists(AssetPhotoStorage.PhotosDirectory))
        {
            Directory.Delete(AssetPhotoStorage.PhotosDirectory, recursive: true);
        }

        foreach (var entry in zip.Entries)
        {
            if (!entry.FullName.StartsWith(PhotosEntryPrefix, StringComparison.Ordinal) || entry.FullName.EndsWith('/'))
            {
                continue; // Nombre vacío al final = entrada de carpeta, no de archivo; nada que extraer ahí.
            }

            var relativePath = entry.FullName[PhotosEntryPrefix.Length..].Replace('/', Path.DirectorySeparatorChar);
            var destinationPath = Path.Combine(AssetPhotoStorage.PhotosDirectory, relativePath);

            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            entry.ExtractToFile(destinationPath, overwrite: true);
        }
    }
}
