using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.ProductName).IsRequired().HasMaxLength(50);
        builder.Property(i => i.Quantity).IsRequired();
        builder.Property(i => i.Price).IsRequired();

        builder.Ignore(i => i.LineTotal);

        builder.HasIndex(i => i.OrderId);
    }
}
