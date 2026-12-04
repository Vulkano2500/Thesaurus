using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> CreateAsync(CategoryFormDto form, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> UpdateAsync(CategoryFormDto form, CancellationToken cancellationToken = default);

    /// <summary>Borrado lógico. Falla si la categoría tiene subcategorías o productos activos (sección 22).</summary>
    Task<Result> DeactivateAsync(int id, CancellationToken cancellationToken = default);
}
