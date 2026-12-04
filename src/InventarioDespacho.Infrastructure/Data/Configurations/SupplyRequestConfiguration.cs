using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventarioDespacho.Infrastructure.Data.Configurations;

public class SupplyRequestConfiguration : IEntityTypeConfiguration<SupplyRequest>
{
    public void Configure(EntityTypeBuilder<SupplyRequest> builder)
    {
        builder.ToTable("SupplyRequests");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.RequestedByName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(r => r.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(r => r.Quantity)
            .HasColumnType("decimal(18,3)");

        builder.Property(r => r.ReviewNotes)
            .HasMaxLength(500);

        builder.Property(r => r.TrackingCode)
            .IsRequired()
            .HasMaxLength(20);

        // Único: es la única "credencial" con la que alguien sin cuenta puede
        // consultar su propia solicitud desde /estado/{codigo} — dos solicitudes
        // con el mismo código serían indistinguibles para quien las hizo.
        builder.HasIndex(r => r.TrackingCode).IsUnique();

        builder.HasIndex(r => r.Status);

        // Restrict, no Cascade: si en algún momento se elimina un producto del
        // catálogo (hoy solo existe desactivación lógica, pero por si cambiara),
        // el historial de solicitudes no debe desaparecer con él.
        builder.HasOne(r => r.Product)
            .WithMany()
            .HasForeignKey(r => r.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
