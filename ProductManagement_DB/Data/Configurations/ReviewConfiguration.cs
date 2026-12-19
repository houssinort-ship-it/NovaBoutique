using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.UserId).IsRequired().HasMaxLength(450);
        builder.Property(r => r.Comment).HasMaxLength(1500);
        builder.Property(r => r.Rating).IsRequired();

        // Un seul avis par client et par article.
        builder.HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();
        builder.HasIndex(r => r.IsApproved);

        builder.HasOne(r => r.Product)
            .WithMany()
            .HasForeignKey(r => r.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
