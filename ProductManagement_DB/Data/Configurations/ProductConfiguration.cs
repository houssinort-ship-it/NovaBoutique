using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.ProductId);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.Price)
            .IsRequired();

        builder.Property(p => p.QteStock)
            .IsRequired();

        builder.Property(p => p.StockAlertThreshold)
            .HasDefaultValue(5);

        builder.Property(p => p.Image)
            .HasMaxLength(260);

        // Index de recherche (nom, catégorie, prix).
        builder.HasIndex(p => p.Name);
        builder.HasIndex(p => p.CategoryId);
        builder.HasIndex(p => p.Price);
        builder.HasIndex(p => p.IsDeleted);

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Suppression douce : les articles supprimés disparaissent de toutes les requêtes.
        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}
