using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventarioDespacho.Infrastructure.Data.Configurations;

public class AssetUnitPhotoConfiguration : IEntityTypeConfiguration<AssetUnitPhoto>
{
    public void Configure(EntityTypeBuilder<AssetUnitPhoto> builder)
    {
        builder.ToTable("AssetUnitPhotos");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.FilePath).IsRequired().HasMaxLength(260); // MAX_PATH de Windows, margen de sobra para una ruta relativa.
        builder.Property(p => p.Notes).HasMaxLength(500);

        builder.HasOne(p => p.AssignmentLog)
            .WithMany()
            .HasForeignKey(p => p.AssignmentLogId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.AssetUnit)
            .WithMany(a => a.Photos)
            .HasForeignKey(p => p.AssetUnitId)
            .OnDelete(DeleteBehavior.Cascade); // Las fotos no tienen sentido sin la unidad a la que documentan.
    }
}
