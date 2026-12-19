using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data.Configurations;

public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages");

        builder.HasKey(i => i.ProductImageId);

        builder.Property(i => i.FileName)
            .IsRequired()
            .HasMaxLength(260);

        builder.Property(i => i.AltText)
            .HasMaxLength(160);

        builder.HasIndex(i => new { i.ProductId, i.Position });

        builder.HasOne(i => i.Product)
            .WithMany(p => p.Images)
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // Même filtre que l'article : une vue d'un article supprimé n'apparaît nulle part.
        builder.HasQueryFilter(i => !i.Product!.IsDeleted);
    }
}
