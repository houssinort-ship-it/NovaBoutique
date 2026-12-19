using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data.Configurations;

public class NewsletterSubscriberConfiguration : IEntityTypeConfiguration<NewsletterSubscriber>
{
    public void Configure(EntityTypeBuilder<NewsletterSubscriber> builder)
    {
        builder.ToTable("NewsletterSubscribers");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Email).IsRequired().HasMaxLength(180);
        builder.Property(n => n.Token).IsRequired().HasMaxLength(64);

        builder.HasIndex(n => n.Email).IsUnique();
        builder.HasIndex(n => n.Token).IsUnique();
    }
}
