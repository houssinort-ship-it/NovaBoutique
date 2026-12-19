using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(c => c.CategoryId);

        builder.Property(c => c.CategoryName)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(c => c.Image)
            .HasMaxLength(260);

        builder.Property(c => c.Description)
            .HasMaxLength(400);

        builder.HasIndex(c => c.CategoryName).IsUnique();
    }
}
