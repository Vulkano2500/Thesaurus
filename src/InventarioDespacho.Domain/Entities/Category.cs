using InventarioDespacho.Domain.Common;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Categoría de producto. Usa autorreferencia (ParentCategoryId) para representar
/// subcategorías en vez de una tabla separada — ver decisión en el documento de
/// arquitectura, sección C.
/// </summary>
public class Category : IEntity
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? ParentCategoryId { get; set; }
    public Category? ParentCategory { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Category> SubCategories { get; set; } = new List<Category>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
