using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventarioDespacho.Infrastructure.Data.Configurations;

public class ProductUnitConfiguration : IEntityTypeConfiguration<ProductUnit>
{
    public void Configure(EntityTypeBuilder<ProductUnit> builder)
    {
        builder.ToTable("ProductUnits");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Name).IsRequired().HasMaxLength(50);
        builder.Property(u => u.Abbreviation).IsRequired().HasMaxLength(10);

        builder.HasIndex(u => u.Name).IsUnique();

        // Sección 6: la estructura debe permitir agregar nuevas unidades desde la UI,
        // pero se siembra un catálogo inicial para no arrancar con el formulario vacío.
        builder.HasData(
            new ProductUnit { Id = 1, Name = "Unidad", Abbreviation = "u" },
            new ProductUnit { Id = 2, Name = "Kilogramo", Abbreviation = "kg" },
            new ProductUnit { Id = 3, Name = "Gramo", Abbreviation = "g" },
            new ProductUnit { Id = 4, Name = "Litro", Abbreviation = "L" },
            new ProductUnit { Id = 5, Name = "Mililitro", Abbreviation = "ml" },
            new ProductUnit { Id = 6, Name = "Caja", Abbreviation = "caja" },
            new ProductUnit { Id = 7, Name = "Paquete", Abbreviation = "paq" },
            new ProductUnit { Id = 8, Name = "Resma", Abbreviation = "resma" },
            new ProductUnit { Id = 9, Name = "Hoja", Abbreviation = "hoja" },
            new ProductUnit { Id = 10, Name = "Metro", Abbreviation = "m" }
        );
    }
}
