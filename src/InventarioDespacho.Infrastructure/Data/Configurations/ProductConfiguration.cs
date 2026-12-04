using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventarioDespacho.Infrastructure.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Sku).IsRequired().HasMaxLength(50);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(150);
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.Property(p => p.Brand).HasMaxLength(100);
        builder.Property(p => p.Model).HasMaxLength(100);
        builder.Property(p => p.Location).HasMaxLength(150);

        builder.Property(p => p.MinStock).HasPrecision(18, 3);
        builder.Property(p => p.RecommendedStock).HasPrecision(18, 3);
        builder.Property(p => p.MaxStock).HasPrecision(18, 3);
        builder.Property(p => p.CurrentPrice).HasPrecision(18, 2);
        builder.Property(p => p.PresentationSize).HasPrecision(18, 3);

        builder.HasIndex(p => p.Sku).IsUnique();
        builder.HasIndex(p => p.Name);

        // Restrict en todas las relaciones salientes de Product: nunca se debe poder
        // borrar en cascada una categoría, unidad o proveedor que tenga productos
        // asociados (sección 22 — integridad referencial e historial nunca se pierde).
        //
        // ⚠️ Esto es sobre relaciones SALIENTES de Product (Product -> Category,
        // etc). Las relaciones ENTRANTES hacia Product (InventoryMovement,
        // PurchaseLine, SupplyRequest -> Product, todas Restrict también, ver
        // sus respectivos *Configuration.cs) son las que
        // IProductRepository.HasBusinessHistoryAsync verifica ANTES de un
        // borrado permanente de producto (ver ProductService.DeletePermanentlyAsync).
        // Si se agrega una nueva relación Restrict ENTRANTE hacia Product,
        // actualizar también ese método, o un borrado permanente podría fallar
        // recién al intentar guardar, con un error menos claro.
        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.BaseUnit)
            .WithMany()
            .HasForeignKey(p => p.BaseUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.PresentationUnit)
            .WithMany()
            .HasForeignKey(p => p.PresentationUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.PreferredSupplier)
            .WithMany()
            .HasForeignKey(p => p.PreferredSupplierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
