using InventarioDespacho.Domain.Common;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Historial append-only de precios de un producto, alimentado automáticamente
/// por compras o ediciones manuales del precio actual.
/// </summary>
public class ProductPriceHistory : IEntity
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public decimal Price { get; set; }
    public DateTime EffectiveDate { get; set; } = DateTime.Now;
    public PriceSource Source { get; set; }
}
