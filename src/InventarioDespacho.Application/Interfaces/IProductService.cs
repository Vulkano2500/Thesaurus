using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> SearchAsync(
        string? searchText, int? categoryId, bool includeInactive, CancellationToken cancellationToken = default);

    Task<Result<ProductFormDto>> GetForEditAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<ProductDto>> CreateAsync(ProductFormDto form, CancellationToken cancellationToken = default);
    Task<Result<ProductDto>> UpdateAsync(ProductFormDto form, CancellationToken cancellationToken = default);

    /// <summary>Borrado lógico — el historial de movimientos del producto nunca se elimina (sección 22).</summary>
    Task<Result> DeactivateAsync(int id, CancellationToken cancellationToken = default);
    Task<Result> ReactivateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Borrado FÍSICO y permanente (a diferencia de <see cref="DeactivateAsync"/>).
    /// Solo permitido si el producto nunca tuvo actividad de negocio real
    /// (nunca se compró, nunca se consumió, nunca se solicitó, nunca se creó
    /// una unidad física de él) — ver el comentario de
    /// IProductRepository.HasBusinessHistoryAsync. Si tuvo algo de eso, falla
    /// con un mensaje claro sugiriendo desactivar en su lugar; nunca borra
    /// parcialmente ni arrastra historial con él.
    /// </summary>
    Task<Result> DeletePermanentlyAsync(int id, CancellationToken cancellationToken = default);
}

public interface IProductUnitService
{
    Task<IReadOnlyList<ProductUnitDto>> GetActiveAsync(CancellationToken cancellationToken = default);
}
