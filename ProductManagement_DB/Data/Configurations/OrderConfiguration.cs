using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.CustomerName).IsRequired().HasMaxLength(120);
        builder.Property(o => o.Email).IsRequired().HasMaxLength(180);
        builder.Property(o => o.Address).IsRequired().HasMaxLength(250);
        builder.Property(o => o.PaymentMethod).HasMaxLength(40);
        builder.Property(o => o.UserId).HasMaxLength(450);

        builder.HasIndex(o => o.UserId);
        builder.HasIndex(o => o.OrderDate);

        builder.HasOne(o => o.User)
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(o => o.Items)
            .WithOne(i => i.Order)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
