using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data.Configurations;

public class PromoCodeConfiguration : IEntityTypeConfiguration<PromoCode>
{
    public void Configure(EntityTypeBuilder<PromoCode> builder)
    {
        builder.ToTable("PromoCodes");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code)
            .IsRequired()
            .HasMaxLength(40);

        builder.HasIndex(p => p.Code)
            .IsUnique();

        builder.Property(p => p.Type)
            .HasConversion<int>();

        builder.Property(p => p.Value)
            .IsRequired();

        builder.Property(p => p.MinOrderAmount)
            .HasDefaultValue(0f);

        builder.Property(p => p.IsActive)
            .HasDefaultValue(true);
    }
}
