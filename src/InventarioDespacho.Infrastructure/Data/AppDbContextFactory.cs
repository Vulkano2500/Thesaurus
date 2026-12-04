using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InventarioDespacho.Infrastructure.Data;

/// <summary>
/// Le permite a las herramientas de EF Core (`dotnet ef migrations add`,
/// `dotnet ef database update`) crear un <see cref="AppDbContext"/> en tiempo
/// de diseño, sin necesitar el contenedor de DI de la aplicación.
///
/// Es necesaria porque `dotnet ef` normalmente descubre el DbContext buscando
/// un método `CreateHostBuilder`/`Program.Main` con la convención de Generic
/// Host de ASP.NET — una app WPF (App.xaml.cs con OnStartup) no sigue esa
/// convención, así que sin esta fábrica las herramientas fallan al intentar
/// construir el contexto. Con esta clase presente en el proyecto, alcanza con
/// apuntar `--project` (y `--startup-project`) a InventarioDespacho.Infrastructure
/// directamente, sin pasar por WPF en absoluto.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlite(DatabasePathProvider.ConnectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}
