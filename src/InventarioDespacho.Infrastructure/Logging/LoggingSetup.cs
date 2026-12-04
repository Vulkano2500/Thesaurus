using Serilog;
using Serilog.Events;

namespace InventarioDespacho.Infrastructure.Logging;

/// <summary>
/// Configura Serilog para escribir logs estructurados en un archivo local, uno por día,
/// bajo %AppData%\InventarioDespacho\logs. Cumple la sección 25 del documento de
/// arquitectura: los errores deben registrarse en archivos locales, sin exponer
/// información técnica al usuario final (eso lo resuelve el manejador global de
/// excepciones en la capa WPF, que traduce el error a un mensaje comprensible y
/// solo escribe el detalle técnico en este log).
/// </summary>
public static class LoggingSetup
{
    /// <summary>
    /// Carpeta local donde se guardan los logs de la aplicación.
    /// </summary>
    public static string LogsDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "InventarioDespacho",
        "logs");

    /// <summary>
    /// Crea y configura el logger raíz de Serilog. Debe llamarse una sola vez,
    /// al arrancar la aplicación, antes de construir el host de inyección de dependencias.
    /// </summary>
    public static Serilog.ILogger CreateLogger()
    {
        Directory.CreateDirectory(LogsDirectory);

        var logFilePath = Path.Combine(LogsDirectory, "inventario-.log");

        return new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                path: logFilePath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
#if DEBUG
            .WriteTo.Debug()
#endif
            .CreateLogger();
    }
}
