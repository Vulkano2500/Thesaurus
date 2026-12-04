using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventarioDespacho.Infrastructure.Data.Configurations;

public class AssetAssignmentLogConfiguration : IEntityTypeConfiguration<AssetAssignmentLog>
{
    public void Configure(EntityTypeBuilder<AssetAssignmentLog> builder)
    {
        builder.ToTable("AssetAssignmentLogs");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Notes).HasMaxLength(500);

        builder.HasIndex(l => new { l.AssetUnitId, l.ReturnedAt });

        builder.HasOne(l => l.AssetUnit)
            .WithMany(a => a.AssignmentLogs)
            .HasForeignKey(l => l.AssetUnitId)
            .OnDelete(DeleteBehavior.Cascade); // El historial de una unidad no tiene sentido sin la unidad.

        // Restrict, no Cascade: una persona desactivada (Person no se elimina
        // físicamente, solo se desactiva — mismo patrón que Category/Supplier)
        // no debe arrastrar su historial de asignaciones con ella.
        builder.HasOne(l => l.Person)
            .WithMany()
            .HasForeignKey(l => l.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
