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

        builder.Property(o => o.OrderNumber).HasMaxLength(30);
        builder.Property(o => o.CustomerName).IsRequired().HasMaxLength(120);
        builder.Property(o => o.Email).IsRequired().HasMaxLength(180);
        builder.Property(o => o.Phone).HasMaxLength(30);
        builder.Property(o => o.Address).IsRequired().HasMaxLength(250);
        builder.Property(o => o.City).HasMaxLength(120);
        builder.Property(o => o.Governorate).HasMaxLength(120);
        builder.Property(o => o.Notes).HasMaxLength(1000);
        builder.Property(o => o.PaymentMethod).HasMaxLength(40);
        builder.Property(o => o.PromoCode).HasMaxLength(40);
        builder.Property(o => o.UserId).HasMaxLength(450);

        builder.Property(o => o.Status)
            .HasConversion<int>();

        // Numéro de commande unique (la contrainte ne porte que sur les lignes renseignées),
        // pour tolérer les commandes historiques sans numéro.
        builder.HasIndex(o => o.OrderNumber)
            .IsUnique()
            .HasFilter("[OrderNumber] IS NOT NULL");
        builder.HasIndex(o => o.UserId);
        builder.HasIndex(o => o.OrderDate);
        builder.HasIndex(o => o.Status);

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
