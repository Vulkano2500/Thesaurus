using System.Windows;
using System.Windows.Threading;
using InventarioDespacho.Application;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Infrastructure;
using InventarioDespacho.Infrastructure.Data;
using InventarioDespacho.Infrastructure.Logging;
using InventarioDespacho.WPF.Localization;
using InventarioDespacho.WPF.Theming;
using InventarioDespacho.WPF.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ILogger = Serilog.ILogger;

namespace InventarioDespacho.WPF;

/// <summary>
/// Punto de entrada y composition root de la aplicación.
///
/// Responsabilidades (Fase 1):
///  1. Configurar Serilog antes que cualquier otra cosa, para poder registrar
///     incluso errores ocurridos durante el propio arranque.
///  2. Construir el <see cref="IHost"/> genérico y registrar los servicios de
///     Application e Infrastructure (AddApplication / AddInfrastructure), más
///     las ventanas/ViewModels de esta capa. El logger de Serilog se mantiene
///     independiente del Host (vía <see cref="Serilog.Log"/> estático) — ningún
///     servicio de este proyecto inyecta Microsoft.Extensions.Logging.ILogger,
///     así que integrar Serilog dentro del Host (paquete Serilog.Extensions.Hosting)
///     no aporta nada funcional, y ese paquete generaba un conflicto de versiones
///     de ensamblado con .NET 10 que solo se manifestaba en el proyecto temporal
///     de compilación de XAML de WPF.
///  3. Instalar manejadores globales de excepciones no controladas, para que la
///     aplicación NUNCA se cierre inesperadamente mostrando un stack trace
///     (sección 27 del documento de arquitectura): el detalle técnico se
///     registra en el log local y al usuario se le muestra un mensaje
///     comprensible.
/// </summary>
public partial class App : System.Windows.Application
{
    /// <summary>
    /// Puerto fijo del portal web de solicitudes (sección "Paso 3" del
    /// documento de implementación del portal). Deliberadamente una constante y
    /// NO un valor leído de <c>AppSetting</c> (a diferencia de la frecuencia de
    /// backups de la Fase 13): <c>ConfigureWebHostDefaults</c>/<c>UseUrls</c>
    /// deben indicarse ANTES de <c>Host.Build()</c>, que a su vez ocurre antes
    /// de que exista ningún <see cref="AppDbContext"/> con el que leer esa
    /// tabla — no hay forma de que el valor salga de la base de datos sin
    /// reestructurar el arranque para abrir una conexión SQLite cruda antes de
    /// construir el host, lo cual es más complejidad de la que amerita un
    /// número de puerto. 5080 evita 80/443 (requieren privilegios de
    /// administrador) y no choca con los puertos típicos de otras herramientas
    /// de oficina.
    /// </summary>
    internal const int PortalPort = 5080;

    private IHost? _host;
    private ILogger? _logger;

    /// <summary>
    /// Scope de duración de toda la app: MainWindow y sus ViewModels (registrados
    /// como Scoped porque dependen del DbContext, que también es Scoped) se
    /// resuelven desde aquí, no desde el proveedor raíz. Resolver un servicio
    /// Scoped directamente desde el host root lanza una excepción de validación
    /// de scopes; crear este scope una sola vez y mantenerlo vivo durante toda la
    /// sesión es el patrón recomendado para apps de escritorio de una sola
    /// ventana con DI (equivalente, aquí, a "una request larga").
    /// </summary>
    private IServiceScope? _appScope;

    protected override async void OnStartup(StartupEventArgs e)
    {
        _logger = LoggingSetup.CreateLogger();
        Serilog.Log.Logger = _logger;

        InstallGlobalExceptionHandlers();

        try
        {
            // Fase 13: si en la sesión anterior el usuario pidió restaurar un
            // backup, esta es la única ventana segura para reemplazar
            // inventario.db — todavía no se construyó ningún AppDbContext ni se
            // abrió ninguna conexión sobre el archivo actual.
            PendingRestoreApplier.ApplyIfPending();

            _host = Host.CreateDefaultBuilder()
                .ConfigureServices(services =>
                {
                    services.AddApplication();
                    services.AddInfrastructure();

                    services.AddScoped<MainViewModel>();
                    services.AddScoped<DashboardViewModel>();
                    services.AddScoped<CategoriesViewModel>();
                    services.AddScoped<ProductsViewModel>();
                    services.AddScoped<InventoryViewModel>();
                    services.AddScoped<ConsumptionViewModel>();
                    services.AddScoped<PersonsViewModel>();
                    services.AddScoped<PersonConsumptionViewModel>();
                    services.AddScoped<SuppliersViewModel>();
                    services.AddScoped<PurchasesViewModel>();
                    services.AddScoped<ComparisonViewModel>();
                    services.AddScoped<PredictionViewModel>();
                    services.AddScoped<CalendarViewModel>();
                    services.AddScoped<ReportsViewModel>();
                    services.AddScoped<BackupViewModel>();
                    services.AddScoped<SupplyRequestsViewModel>();
                    services.AddScoped<AssetUnitsViewModel>();
                    services.AddScoped<AssetCatalogViewModel>();
                    services.AddScoped<RemotePanelViewModel>();
                    services.AddScoped<SettingsViewModel>();
                    services.AddScoped<MainWindow>();
                })
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    // "0.0.0.0", no "localhost": es lo que permite que otros
                    // dispositivos de la red local (celulares, otras PCs)
                    // alcancen el portal, no solo esta misma máquina — ver Paso 3
                    // del documento de implementación del portal. Kestrel no
                    // necesita "netsh http add urlacl" ni ejecutar como
                    // administrador para esto (a diferencia de HttpListener); el
                    // único paso manual pendiente del lado del usuario es
                    // aceptar el permiso de Firewall de Windows la primera vez
                    // que lo pregunte (documentado en el README del portal).
                    webBuilder.UseUrls($"http://0.0.0.0:{PortalPort}");
                    webBuilder.UseStartup<PortalStartup>();
                })
                .Build();

            _host.Start();

            using (var migrationScope = _host.Services.CreateScope())
            {
                var dbContext = migrationScope.ServiceProvider.GetRequiredService<Infrastructure.Data.AppDbContext>();
                // Aplica las migraciones pendientes (crea inventario.db la primera vez).
                // Requiere que ya exista al menos una migración generada con
                // `dotnet ef migrations add` — ver README de la Fase 2.
                dbContext.Database.Migrate();
            }

            // Pantalla de Configuración: aplicar el tema/idioma guardados ANTES de
            // mostrar MainWindow, para que arranque ya con la preferencia puesta
            // (nunca se ve, ni por un instante, el tema/idioma por defecto y
            // después "saltar" al guardado). OnStartup es async solo por este
            // await — el resto del método sigue igual de síncrono que antes.
            using (var settingsScope = _host.Services.CreateScope())
            {
                var settingsService = settingsScope.ServiceProvider.GetRequiredService<ISettingsService>();
                var preferences = await settingsService.GetPreferencesAsync();
                ThemeManager.Apply(preferences.Theme);
                Strings.Instance.SetLanguage(preferences.Language);
            }

            _appScope = _host.Services.CreateScope();
            var mainWindow = _appScope.ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();

            // Fase 13: backup automático según AppSetting (Backup.AutoEnabled /
            // FrequencyDays). Fire-and-forget deliberado: no debe retrasar el
            // arranque de la ventana principal si la copia tarda.
            _ = RunAutoBackupIfDueAsync();

            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            // Un fallo aquí significa que la app no puede ni siquiera arrancar
            // (ej. no se pudo crear la carpeta de logs, o un servicio mal
            // registrado). Se registra igual y se informa al usuario antes de
            // cerrar, en vez de dejar que Windows muestre un error genérico.
            _logger.Error(ex, "Error fatal durante el arranque de la aplicación.");

            MessageBox.Show(
                "No fue posible iniciar la aplicación. Revise el archivo de log para más detalles:\n" +
                LoggingSetup.LogsDirectory,
                "Error al iniciar",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.Information("Cerrando la aplicación.");
        Serilog.Log.CloseAndFlush();

        _appScope?.Dispose();
        _host?.Dispose();

        base.OnExit(e);
    }

    /// <summary>
    /// Genera un backup automático si corresponde según la configuración guardada
    /// (sección 23, Fase 13). Corre en segundo plano usando su propio scope de DI
    /// —nunca <see cref="_appScope"/>— para no competir con el AppDbContext que
    /// ya está usando la ventana principal.
    /// </summary>
    private async Task RunAutoBackupIfDueAsync()
    {
        if (_host is null)
        {
            return;
        }

        try
        {
            using var scope = _host.Services.CreateScope();
            var backupService = scope.ServiceProvider.GetRequiredService<IBackupService>();

            if (await backupService.IsAutoBackupDueAsync())
            {
                var result = await backupService.CreateBackupAsync();
                if (result.IsSuccess)
                {
                    _logger?.Information("Backup automático creado al iniciar la aplicación: {FileName}", result.Value.FileName);
                }
                else
                {
                    _logger?.Warning("El backup automático de inicio no se pudo completar: {Error}", result.Error);
                }
            }
        }
        catch (Exception ex)
        {
            // Un backup automático fallido nunca debe afectar el uso normal de la
            // app; se registra y listo, el usuario puede seguir usando un backup manual.
            _logger?.Warning(ex, "No se pudo generar el backup automático de inicio.");
        }
    }

    /// <summary>
    /// Instala los tres puntos donde puede llegar una excepción no controlada en
    /// una app WPF: el hilo de UI (Dispatcher), cualquier hilo de background
    /// (AppDomain) y tareas async cuyo resultado nunca se esperó (TaskScheduler).
    /// En los tres casos: se registra el detalle técnico completo en el log y se
    /// muestra al usuario un mensaje genérico y comprensible, nunca el mensaje
    /// crudo de la excepción.
    /// </summary>
    private void InstallGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            _logger?.Error(args.Exception, "Excepción no controlada en el hilo de interfaz.");
            ShowFriendlyError();
            args.Handled = true; // Evita que WPF cierre la aplicación de forma abrupta.
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            var exception = args.ExceptionObject as Exception;
            _logger?.Fatal(exception, "Excepción no controlada fuera del hilo de interfaz (IsTerminating={IsTerminating}).", args.IsTerminating);

            // Cuando IsTerminating es true, el proceso va a cerrarse de todas formas
            // (esta excepción no se puede "manejar"); igual se deja constancia en el log.
            if (!args.IsTerminating)
            {
                ShowFriendlyError();
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            _logger?.Error(args.Exception, "Excepción no observada en una tarea en segundo plano.");
            args.SetObserved(); // Evita que el proceso termine por una tarea "olvidada".
        };
    }

    private static void ShowFriendlyError()
    {
        MessageBox.Show(
            "Ocurrió un problema inesperado. La operación no se pudo completar, pero la " +
            "aplicación seguirá funcionando. El detalle técnico quedó registrado en el log local.",
            "Ocurrió un problema",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }
}
