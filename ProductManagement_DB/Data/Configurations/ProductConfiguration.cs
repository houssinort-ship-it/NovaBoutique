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

        builder.Property(p => p.Slug)
            .HasMaxLength(160);

        builder.Property(p => p.Description)
            .HasMaxLength(2000);

        builder.Property(p => p.Material)
            .HasMaxLength(120);

        builder.Property(p => p.Dimensions)
            .HasMaxLength(120);

        // Prix promotionnel facultatif.
        builder.Property(p => p.PromoPrice);

        // Note moyenne et nombre d'avis : recalculés à partir des avis clients.
        builder.Property(p => p.RatingAverage)
            .HasDefaultValue(0d);

        builder.Property(p => p.RatingCount)
            .HasDefaultValue(0);

        // Adresse de fiche unique ; l'index est filtré pour tolérer les lignes
        // historiques dont le slug n'a pas encore été calculé.
        builder.HasIndex(p => p.Slug)
            .IsUnique()
            .HasFilter("[Slug] IS NOT NULL");

        // Index de recherche (nom, catégorie, prix).
        builder.HasIndex(p => p.Name);
        builder.HasIndex(p => p.CategoryId);
        builder.HasIndex(p => p.Price);
        builder.HasIndex(p => p.RatingAverage);
        builder.HasIndex(p => p.IsDeleted);

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Suppression douce : les articles supprimés disparaissent de toutes les requêtes.
        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}
