using InventarioDespacho.Domain.Entities;

namespace InventarioDespacho.Domain.Interfaces;

public interface IProductRepository : IRepository<Product>
{
    /// <summary>Producto con Category y BaseUnit cargados, para mostrar/editar en la UI.</summary>
    Task<Product?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista de productos con Category y BaseUnit cargados. searchText filtra por
    /// nombre, SKU, marca o proveedor (sección 21); categoryId filtra por categoría.
    /// </summary>
    Task<IReadOnlyList<Product>> SearchAsync(string? searchText, int? categoryId, bool includeInactive, CancellationToken cancellationToken = default);

    /// <summary>True si ya existe otro producto activo con el mismo SKU.</summary>
    Task<bool> SkuExistsAsync(string sku, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cantidad de productos activos cuyo SKU empieza con <paramref name="prefix"/> —
    /// usado para generar el correlativo del SKU automático (ej. "ELE-260825" -&gt; cuántos ya hay hoy en esa categoría).
    /// </summary>
    Task<int> CountBySkuPrefixAsync(string prefix, CancellationToken cancellationToken = default);

    /// <summary>
    /// True si el producto tiene algún registro que representa actividad de
    /// negocio real: algún movimiento de inventario (consumo/ajuste), alguna
    /// compra registrada, alguna solicitud de suministro vinculada, o alguna
    /// unidad física (AssetUnit) creada — sin importar si esa unidad está
    /// actualmente asignada o no. Usado para decidir si es seguro borrar el
    /// producto por completo (opción A del borrado permanente, ver
    /// ProductService.DeletePermanentlyAsync): un producto SIN nada de esto
    /// nunca se usó de verdad, así que borrarlo del todo no pierde ningún
    /// historial. El borrado en sí usa el <see cref="IRepository{T}.Remove"/>
    /// heredado — no hace falta un método nuevo para eso, las cascadas
    /// necesarias (fotos, historial de asignación, historial de precios,
    /// alertas, vínculos con proveedores) ya están configuradas en cada
    /// Configuration correspondiente.
    /// </summary>
    Task<bool> HasBusinessHistoryAsync(int productId, CancellationToken cancellationToken = default);
}
