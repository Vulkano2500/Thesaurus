using InventarioDespacho.Domain.Common;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Producto controlado por el sistema (alimento, artículo de limpieza, papelería,
/// herramienta, etc.). Ver secciones 6 y 7 del documento de arquitectura.
/// </summary>
public class Product : IEntity
{
    public int Id { get; set; }
    public required string Sku { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int BaseUnitId { get; set; }
    public ProductUnit BaseUnit { get; set; } = null!;

    /// <summary>
    /// Presentación comercial en la que viene el producto (ej. el café viene en
    /// paquetes de 250 gramos, el limpiador de pisos en botellas de 1 litro) —
    /// puramente informativa/descriptiva. NO cambia cómo se cuenta el stock: el
    /// stock sigue siempre en <see cref="BaseUnit"/> (sección H, decisión #4 —
    /// SUM sobre InventoryMovement). Ambos son opcionales y van de a par: o los
    /// dos tienen valor, o ninguno (ver ProductFormValidator).
    /// </summary>
    public decimal? PresentationSize { get; set; }

    public int? PresentationUnitId { get; set; }
    public ProductUnit? PresentationUnit { get; set; }

    public ProductType ProductType { get; set; } = ProductType.Consumible;

    /// <summary>
    /// Solo aplica a productos Reutilizables. Si es true, el producto tiene
    /// unidades físicas individuales rastreadas en <see cref="AssetUnits"/>
    /// (ver decisión #1 del documento de arquitectura).
    /// </summary>
    public bool TrackIndividualUnits { get; set; }

    public decimal MinStock { get; set; }
    public decimal RecommendedStock { get; set; }
    public decimal MaxStock { get; set; }

    public decimal CurrentPrice { get; set; }

    public string? Brand { get; set; }
    public string? Model { get; set; }

    public int? PreferredSupplierId { get; set; }
    public Supplier? PreferredSupplier { get; set; }

    public string? Location { get; set; }
    public DateTime? ExpirationDate { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ICollection<AssetUnit> AssetUnits { get; set; } = new List<AssetUnit>();
    public ICollection<ProductPriceHistory> PriceHistory { get; set; } = new List<ProductPriceHistory>();
    public ICollection<ProductSupplier> Suppliers { get; set; } = new List<ProductSupplier>();
    public ICollection<InventoryMovement> Movements { get; set; } = new List<InventoryMovement>();
}
