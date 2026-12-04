using InventarioDespacho.Domain.Common;

namespace InventarioDespacho.Domain.Interfaces;

/// <summary>
/// Operaciones CRUD comunes a cualquier entidad con Id entero. Los repositorios
/// específicos (ICategoryRepository, IProductRepository...) heredan de esta
/// interfaz y agregan las consultas propias de su entidad.
/// Los métodos no llaman a SaveChanges: eso es responsabilidad de
/// <see cref="IUnitOfWork"/>, para poder combinar varias operaciones en una sola
/// transacción cuando haga falta.
/// </summary>
public interface IRepository<T> where T : class, IEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Remove(T entity);
}
