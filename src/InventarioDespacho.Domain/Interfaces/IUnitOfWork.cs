namespace InventarioDespacho.Domain.Interfaces;

/// <summary>
/// Confirma en una sola transacción los cambios realizados a través de uno o
/// varios repositorios. Los Services de Application inyectan esta interfaz junto
/// con los repositorios que necesiten, y llaman a <see cref="SaveChangesAsync"/>
/// una sola vez al final de cada caso de uso.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación dentro de una transacción explícita de base de datos.
    /// Necesario cuando un caso de uso requiere más de un SaveChangesAsync
    /// intermedio para poder encadenar entidades (ej. registrar una compra: se
    /// guarda primero la compra con sus líneas para obtener sus Id, y luego se
    /// crean los movimientos de inventario que referencian esas líneas) — sin
    /// esto, un fallo a mitad de camino dejaría la compra guardada sin sus
    /// movimientos de entrada correspondientes.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
}
