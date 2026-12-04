using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventarioDespacho.Infrastructure.Data.Configurations;

public class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        builder.ToTable("InventoryMovements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Quantity).HasPrecision(18, 3);
        builder.Property(m => m.Reason).HasMaxLength(250);
        builder.Property(m => m.Notes).HasMaxLength(500);
        builder.Property(m => m.RegisteredByUserId).HasMaxLength(100);

        // Índice compuesto: es la consulta más frecuente del sistema (calcular
        // stock actual de un producto sumando sus movimientos por tipo).
        builder.HasIndex(m => new { m.ProductId, m.MovementType });
        builder.HasIndex(m => m.Date);
        builder.HasIndex(m => m.BatchId);

        builder.HasOne(m => m.Product)
            .WithMany(p => p.Movements)
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.Restrict); // El historial de movimientos nunca se pierde (sección 22).

        builder.HasOne(m => m.Unit)
            .WithMany()
            .HasForeignKey(m => m.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.ResponsiblePerson)
            .WithMany()
            .HasForeignKey(m => m.ResponsiblePersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.PurchaseLine)
            .WithOne(pl => pl.Movement)
            .HasForeignKey<InventoryMovement>(m => m.PurchaseLineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
