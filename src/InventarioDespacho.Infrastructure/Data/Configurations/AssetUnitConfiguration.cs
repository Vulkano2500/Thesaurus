using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventarioDespacho.Infrastructure.Data.Configurations;

public class AssetUnitConfiguration : IEntityTypeConfiguration<AssetUnit>
{
    public void Configure(EntityTypeBuilder<AssetUnit> builder)
    {
        builder.ToTable("AssetUnits");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.AssetCode).IsRequired().HasMaxLength(50);
        builder.Property(a => a.Notes).HasMaxLength(500);
        builder.Property(a => a.UpdatedAt).IsConcurrencyToken();

        builder.HasIndex(a => a.AssetCode).IsUnique();
        // Corrección deliberada: el índice único original era compuesto
        // (ProductId, AssetCode), lo que en teoría permitía que dos productos
        // distintos tuvieran unidades con el mismo código. Un código de
        // barras/QR se escanea sin contexto de a qué producto pertenece (Feature
        // 1 del documento de código de barras/fotos/asignación) — con el índice
        // compuesto, dos unidades podrían compartir código y un escaneo físico
        // sería ambiguo. El índice único ahora es global sobre AssetCode.

        builder.HasOne(a => a.Product)
            .WithMany(p => p.AssetUnits)
            .HasForeignKey(a => a.ProductId)
            .OnDelete(DeleteBehavior.Cascade); // Las unidades físicas sí desaparecen con su producto.

        builder.HasOne(a => a.AssignedPerson)
            .WithMany()
            .HasForeignKey(a => a.AssignedPersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
