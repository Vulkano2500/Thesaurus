using InventarioDespacho.Domain.Entities;

namespace InventarioDespacho.Domain.Interfaces;

public interface ICategoryRepository : IRepository<Category>
{
    /// <summary>Categorías activas, con su categoría padre cargada (para mostrar en árbol/combo).</summary>
    Task<IReadOnlyList<Category>> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>True si existe otra categoría activa con el mismo nombre (case-insensitive).</summary>
    Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>True si la categoría tiene subcategorías activas — bloquea su desactivación.</summary>
    Task<bool> HasActiveSubCategoriesAsync(int categoryId, CancellationToken cancellationToken = default);

    /// <summary>True si la categoría tiene productos activos asociados — bloquea su desactivación.</summary>
    Task<bool> HasActiveProductsAsync(int categoryId, CancellationToken cancellationToken = default);
}
