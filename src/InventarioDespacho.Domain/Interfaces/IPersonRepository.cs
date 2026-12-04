using InventarioDespacho.Domain.Entities;

namespace InventarioDespacho.Domain.Interfaces;

public interface IPersonRepository : IRepository<Person>
{
    Task<IReadOnlyList<Person>> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>Todas las personas, activas e inactivas, ordenadas por nombre — para el listado con opción de reactivar.</summary>
    Task<IReadOnlyList<Person>> GetAllOrderedAsync(CancellationToken cancellationToken = default);
}
