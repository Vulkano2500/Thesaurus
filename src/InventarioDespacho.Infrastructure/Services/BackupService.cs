using System.Globalization;
using System.IO.Compression;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Infrastructure.Data;
using InventarioDespacho.Infrastructure.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Services;

/// <summary>
/// Implementación de <see cref="IBackupService"/> (sección 23, Fase 13). Vive en
/// Infrastructure —no en Application, ver comentario de la interfaz— porque
/// copia archivos y abre conexiones SQLite propias en vez de pasar por
/// repositorios.
///
/// Cada backup es un único archivo .zip con dos partes:
///   - "inventario.db": copia de la base, hecha con la API nativa de backup de
///     Microsoft.Data.Sqlite (SqliteConnection.BackupDatabase), que hace un
///     checkpoint del WAL antes de copiar y por lo tanto es segura de usar
///     sobre una base en uso —a diferencia de File.Copy, que podría copiar un
///     archivo a mitad de una escritura.
///   - "asset-photos/...": copia completa de AssetPhotoStorage.PhotosDirectory
///     (las fotos de estado de las unidades — ver AssetUnitsView), con la
///     misma estructura de carpetas que en disco.
///
/// Antes (antes de agregar el respaldo de fotos) cada backup era un .db suelto
/// sin comprimir. Los backups viejos con esa extensión, si quedan en la
/// carpeta Backups/, siguen apareciendo en la lista (ver GetBackupsAsync) y
/// se pueden seguir restaurando —solo que, al no incluir fotos, restaurarlos
/// no toca la carpeta asset-photos— para no perder backups reales que alguien
/// ya haya generado antes de este cambio.
/// </summary>
public class BackupService : IBackupService
{
    private const string AutoEnabledKey = "Backup.AutoEnabled";
    private const string FrequencyDaysKey = "Backup.FrequencyDays";
    private const string LastBackupDateKey = "Backup.LastBackupDate";

    private const bool DefaultAutoEnabled = true;
    private const int DefaultFrequencyDays = 1;

    private const string DateFormat = "O"; // round-trip ISO 8601, sin ambigüedad de cultura al parsear.
    private const string BackupFilePrefix = "inventario_";
    private const string PreRestoreFilePrefix = "inventario_antes-de-restaurar_";

    /// <summary>Nombre de la entrada de la base de datos dentro del .zip.</summary>
    private const string DatabaseEntryName = "inventario.db";

    /// <summary>Prefijo de las entradas de fotos dentro del .zip — coincide con el nombre de carpeta real en disco (AssetPhotoStorage.PhotosDirectory).</summary>
    private const string PhotosEntryPrefix = "asset-photos/";

    private readonly AppDbContext _context;

    public BackupService(AppDbContext context)
    {
        _context = context;
    }

    private static string BackupsDirectory
    {
        get
        {
            var dir = Path.Combine(DatabasePathProvider.DataDirectory, "Backups");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public async Task<Result<BackupInfoDto>> CreateBackupAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var fileName = $"{BackupFilePrefix}{DateTime.Now:yyyy-MM-dd_HHmmss}.zip";
            var info = await CreateBackupZipAsync(fileName, cancellationToken);

            await SetSettingAsync(LastBackupDateKey, DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture), cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return Result.Success(info);
        }
        catch (Exception ex)
        {
            return Result.Failure<BackupInfoDto>($"No se pudo crear el backup: {ex.Message}");
        }
    }

    public Task<IReadOnlyList<BackupInfoDto>> GetBackupsAsync(CancellationToken cancellationToken = default)
    {
        // Se listan juntos el formato nuevo (.zip, con fotos) y el viejo (.db
        // suelto, sin fotos, de antes de este cambio) — ver el comentario de
        // la clase sobre por qué no se descartan los backups viejos.
        var files = Directory.Exists(BackupsDirectory)
            ? Directory.GetFiles(BackupsDirectory, $"{BackupFilePrefix}*.zip")
                .Concat(Directory.GetFiles(BackupsDirectory, $"{BackupFilePrefix}*.db"))
            : Enumerable.Empty<string>();

        var backups = files
            .Select(path => new FileInfo(path))
            .Select(fi => new BackupInfoDto(fi.Name, fi.CreationTime, fi.Length))
            .OrderByDescending(b => b.CreatedAt)
            .ToList();

        return Task.FromResult<IReadOnlyList<BackupInfoDto>>(backups);
    }

    public async Task<Result> RestoreBackupAsync(string fileName, CancellationToken cancellationToken = default)
    {
        var sourcePath = Path.Combine(BackupsDirectory, fileName);

        if (!File.Exists(sourcePath))
        {
            return Result.Failure("El backup seleccionado ya no existe en el disco.");
        }

        try
        {
            // Antes de restaurar, se resguarda el estado actual (base + fotos)
            // con un nombre identificable — así "restaurar" nunca es una
            // operación irreversible, aunque el usuario se haya equivocado de
            // backup.
            var safetyFileName = $"{PreRestoreFilePrefix}{DateTime.Now:yyyy-MM-dd_HHmmss}.zip";
            await CreateBackupZipAsync(safetyFileName, cancellationToken);

            // La restauración real no se hace en caliente (la conexión actual de
            // esta sesión sigue abierta sobre inventario.db, y las fotos podrían
            // estar mostrándose en alguna pantalla). Se copia el backup elegido
            // a un archivo temporal —conservando su extensión original, .zip o
            // el .db suelto de un backup viejo— y PendingRestoreApplier lo
            // aplica al inicio de la próxima sesión, antes de abrir ninguna
            // conexión ni cargar ninguna foto.
            var pendingPath = PendingRestoreApplier.PendingRestoreFilePath + Path.GetExtension(sourcePath);
            File.Copy(sourcePath, pendingPath, overwrite: true);

            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure($"No se pudo preparar la restauración: {ex.Message}");
        }
    }

    public async Task<bool> IsAutoBackupDueAsync(CancellationToken cancellationToken = default)
    {
        var settings = await GetSettingsAsync(cancellationToken);

        if (!settings.AutoEnabled)
        {
            return false;
        }

        if (settings.LastBackupDate is null)
        {
            return true; // Nunca se hizo un backup todavía.
        }

        return (DateTime.Now - settings.LastBackupDate.Value).TotalDays >= settings.FrequencyDays;
    }

    public async Task<BackupSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var autoEnabledRaw = await GetSettingAsync(AutoEnabledKey, cancellationToken);
        var frequencyRaw = await GetSettingAsync(FrequencyDaysKey, cancellationToken);
        var lastBackupRaw = await GetSettingAsync(LastBackupDateKey, cancellationToken);

        var autoEnabled = autoEnabledRaw is not null && bool.TryParse(autoEnabledRaw, out var parsedEnabled)
            ? parsedEnabled
            : DefaultAutoEnabled;

        var frequencyDays = frequencyRaw is not null && int.TryParse(frequencyRaw, out var parsedFrequency) && parsedFrequency > 0
            ? parsedFrequency
            : DefaultFrequencyDays;

        DateTime? lastBackupDate = lastBackupRaw is not null &&
            DateTime.TryParse(lastBackupRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsedDate)
                ? parsedDate
                : null;

        return new BackupSettingsDto(autoEnabled, frequencyDays, lastBackupDate);
    }

    public async Task<Result> UpdateSettingsAsync(bool autoEnabled, int frequencyDays, CancellationToken cancellationToken = default)
    {
        if (frequencyDays <= 0)
        {
            return Result.Failure("La frecuencia de backup automático debe ser de al menos 1 día.");
        }

        await SetSettingAsync(AutoEnabledKey, autoEnabled.ToString(CultureInfo.InvariantCulture), cancellationToken);
        await SetSettingAsync(FrequencyDaysKey, frequencyDays.ToString(CultureInfo.InvariantCulture), cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    /// <summary>
    /// Arma un backup completo (base + fotos) como un único .zip en Backups/.
    /// Paso 1: copia inventario.db a un archivo TEMPORAL usando la API nativa
    /// de backup de SQLite (segura sobre una base abierta, ver el comentario de
    /// la clase). Paso 2: arma el .zip final agregando ese .db temporal como
    /// "inventario.db" y, si existe, todo el contenido de
    /// AssetPhotoStorage.PhotosDirectory bajo "asset-photos/", preservando la
    /// misma estructura de subcarpetas que en disco (una por AssetUnitId). El
    /// .db temporal se borra al final tanto si todo sale bien como si falla a
    /// mitad de camino.
    /// </summary>
    private static async Task<BackupInfoDto> CreateBackupZipAsync(string fileName, CancellationToken cancellationToken)
    {
        var destinationPath = Path.Combine(BackupsDirectory, fileName);
        var tempDbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");

        try
        {
            await using (var source = new SqliteConnection(DatabasePathProvider.ConnectionString))
            {
                await source.OpenAsync(cancellationToken);

                await using var destination = new SqliteConnection($"Data Source={tempDbPath}");
                await destination.OpenAsync(cancellationToken);

                source.BackupDatabase(destination);
            }

            using (var zip = ZipFile.Open(destinationPath, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(tempDbPath, DatabaseEntryName, CompressionLevel.Optimal);

                if (Directory.Exists(AssetPhotoStorage.PhotosDirectory))
                {
                    foreach (var photoPath in Directory.EnumerateFiles(AssetPhotoStorage.PhotosDirectory, "*", SearchOption.AllDirectories))
                    {
                        var relativePath = Path.GetRelativePath(AssetPhotoStorage.PhotosDirectory, photoPath)
                            .Replace(Path.DirectorySeparatorChar, '/'); // separador de ruta siempre '/' DENTRO del zip, sin importar el sistema operativo.

                        zip.CreateEntryFromFile(photoPath, PhotosEntryPrefix + relativePath, CompressionLevel.Optimal);
                    }
                }
            }
        }
        finally
        {
            if (File.Exists(tempDbPath))
            {
                File.Delete(tempDbPath);
            }
        }

        var fileInfo = new FileInfo(destinationPath);
        return new BackupInfoDto(fileInfo.Name, fileInfo.CreationTime, fileInfo.Length);
    }

    private async Task<string?> GetSettingAsync(string key, CancellationToken cancellationToken)
    {
        var setting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        return setting?.Value;
    }

    private async Task SetSettingAsync(string key, string value, CancellationToken cancellationToken)
    {
        var setting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);

        if (setting is null)
        {
            _context.AppSettings.Add(new AppSetting { Key = key, Value = value });
        }
        else
        {
            setting.Value = value;
        }
    }
}
