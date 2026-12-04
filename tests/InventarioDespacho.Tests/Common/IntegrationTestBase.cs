using InventarioDespacho.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Tests.Common;

/// <summary>
/// Base para las pruebas de integración de la Fase 14: construye un
/// <see cref="AppDbContext"/> real contra una base SQLite en memoria
/// ("Data Source=:memory:"), manteniendo la conexión abierta durante toda la
/// vida del test (una base SQLite en memoria desaparece en cuanto se cierra su
/// única conexión). Usa <c>EnsureCreated()</c> en vez de aplicar migraciones,
/// que alcanza para probar mapeo EF Core / consultas LINQ-to-SQL y es
/// considerablemente más rápido que correr todas las migraciones en cada test.
///
/// Se usa para las clases concretas de Infrastructure que no se pueden mockear
/// con Moq porque no dependen de una interfaz de repositorio (ej.
/// ProductStockCalculator, BackupService), y para los pocos casos donde lo que
/// se quiere validar es justamente el mapeo o una consulta específica.
/// </summary>
public abstract class IntegrationTestBase : IDisposable
{
    private readonly SqliteConnection _connection;
    protected readonly AppDbContext Context;

    protected IntegrationTestBase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }
}
