using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

/// <summary>
/// Backups manuales/automáticos de inventario.db y restauración (sección 23 del
/// documento de arquitectura). A diferencia de los demás servicios de
/// Application, la implementación real no vive en Application sino en
/// Infrastructure (<c>InventarioDespacho.Infrastructure.Services.BackupService</c>):
/// esta operación necesita tocar el sistema de archivos y abrir conexiones
/// SQLite directamente (vía la API nativa de backup de Microsoft.Data.Sqlite),
/// algo que Application no hace para ningún otro caso de uso. Application solo
/// define el contrato (puerto), Infrastructure lo implementa (adaptador), igual
/// que con cualquier otra interfaz de este proyecto.
/// </summary>
public interface IBackupService
{
    /// <summary>Crea un backup inmediato de inventario.db y actualiza Backup.LastBackupDate.</summary>
    Task<Result<BackupInfoDto>> CreateBackupAsync(CancellationToken cancellationToken = default);

    /// <summary>Backups existentes en la carpeta Backups/, ordenados por fecha descendente.</summary>
    Task<IReadOnlyList<BackupInfoDto>> GetBackupsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Prepara la restauración del backup indicado. No reemplaza inventario.db
    /// en caliente (la conexión actual sigue abierta) — antes crea un backup de
    /// seguridad del estado actual y luego deja marcado el backup elegido para
    /// aplicarse en el próximo arranque de la aplicación (ver
    /// PendingRestoreApplier). El llamador debe pedirle al usuario que reinicie
    /// la app para completar la restauración.
    /// </summary>
    Task<Result> RestoreBackupAsync(string fileName, CancellationToken cancellationToken = default);

    /// <summary>True si, según Backup.AutoEnabled/FrequencyDays/LastBackupDate, corresponde generar un backup automático ahora.</summary>
    Task<bool> IsAutoBackupDueAsync(CancellationToken cancellationToken = default);

    /// <summary>Configuración actual de backup automático (con valores por defecto si nunca se configuró).</summary>
    Task<BackupSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Actualiza si el backup automático está habilitado y cada cuántos días debe correr.</summary>
    Task<Result> UpdateSettingsAsync(bool autoEnabled, int frequencyDays, CancellationToken cancellationToken = default);
}
