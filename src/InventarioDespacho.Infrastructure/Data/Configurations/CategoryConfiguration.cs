using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventarioDespacho.Infrastructure.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.Description)
            .HasMaxLength(500);

        // Autorreferencia para subcategorías. Restrict: no se puede borrar una
        // categoría padre en cascada arrastrando sus hijas silenciosamente.
        builder.HasOne(c => c.ParentCategory)
            .WithMany(c => c.SubCategories)
            .HasForeignKey(c => c.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.Name);

        // Sección 5: catálogo inicial sugerido, no una limitación — el usuario puede
        // editarlo, eliminarlo o agregar categorías propias desde la UI.
        var seedDate = new DateTime(2026, 1, 1);
        builder.HasData(
            new { Id = 1, Name = "Alimentos", IsActive = true, CreatedAt = seedDate },
            new { Id = 2, Name = "Limpieza", IsActive = true, CreatedAt = seedDate },
            new { Id = 3, Name = "Papelería", IsActive = true, CreatedAt = seedDate },
            new { Id = 4, Name = "Herramientas y Utensilios", IsActive = true, CreatedAt = seedDate }
        );
    }
}
