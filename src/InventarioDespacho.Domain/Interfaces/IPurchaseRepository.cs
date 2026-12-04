using InventarioDespacho.Domain.Entities;

namespace InventarioDespacho.Domain.Interfaces;

public interface IPurchaseRepository : IRepository<Purchase>
{
    /// <summary>Compras más recientes con Supplier y Lines.Product cargados, para el historial de la UI.</summary>
    Task<IReadOnlyList<Purchase>> GetRecentAsync(int count, CancellationToken cancellationToken = default);

    /// <summary>Suma de TotalAmount de las compras en un rango de fechas — sí es válido sumar, a diferencia de las cantidades, porque el monto siempre está en la misma moneda.</summary>
    Task<decimal> GetTotalAmountInRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Compras completas (con líneas, producto, proveedor) en un rango de fechas — para el reporte de Compras/Gastos.</summary>
    Task<IReadOnlyList<Purchase>> GetInRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
