namespace InventarioDespacho.Infrastructure.Data;

/// <summary>
/// Ruta local donde vive inventario.db, análoga a LoggingSetup.LogsDirectory.
/// Se guarda en %AppData%\InventarioDespacho, no junto al ejecutable, para que
/// sobreviva a una reinstalación/actualización de la aplicación.
/// </summary>
public static class DatabasePathProvider
{
    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "InventarioDespacho");

    public static string DatabaseFilePath { get; } = Path.Combine(DataDirectory, "inventario.db");

    public static string ConnectionString
    {
        get
        {
            Directory.CreateDirectory(DataDirectory);
            return $"Data Source={DatabaseFilePath}";
        }
    }
}
