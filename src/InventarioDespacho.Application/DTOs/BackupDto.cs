namespace InventarioDespacho.Application.DTOs;

/// <summary>
/// Representa un archivo de backup ya existente en el disco (carpeta
/// Backups/ dentro de DatabasePathProvider.DataDirectory).
/// </summary>
public record BackupInfoDto(string FileName, DateTime CreatedAt, long SizeInBytes)
{
    /// <summary>Tamaño legible para mostrar en la UI, sin exponer bytes crudos.</summary>
    public string SizeDisplay => SizeInBytes < 1024 * 1024
        ? $"{SizeInBytes / 1024.0:F1} KB"
        : $"{SizeInBytes / 1024.0 / 1024.0:F1} MB";
}

/// <summary>
/// Configuración de backup automático, persistida en AppSetting (claves
/// Backup.AutoEnabled, Backup.FrequencyDays, Backup.LastBackupDate).
/// </summary>
public record BackupSettingsDto(bool AutoEnabled, int FrequencyDays, DateTime? LastBackupDate);
