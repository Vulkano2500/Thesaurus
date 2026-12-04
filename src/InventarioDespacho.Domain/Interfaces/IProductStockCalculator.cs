namespace InventarioDespacho.Domain.Interfaces;

/// <summary>
/// Calcula el stock actual de un producto en tiempo real, agregando su historial
/// de InventoryMovement (sección H del documento de arquitectura — decisión #4:
/// no existe una tabla de stock cacheado).
/// </summary>
public interface IProductStockCalculator
{
    Task<decimal> GetCurrentStockAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>Variante en lote, para no ejecutar N consultas al pintar una grilla de N productos.</summary>
    Task<IReadOnlyDictionary<int, decimal>> GetCurrentStockAsync(IEnumerable<int> productIds, CancellationToken cancellationToken = default);
}
