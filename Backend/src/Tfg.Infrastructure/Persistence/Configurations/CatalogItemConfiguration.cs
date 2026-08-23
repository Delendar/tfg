using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="CatalogItem"/> con la tabla <c>catalog_items</c>.
/// </summary>
public class CatalogItemConfiguration : IEntityTypeConfiguration<CatalogItem>
{
    public void Configure(EntityTypeBuilder<CatalogItem> builder)
    {
        builder.ToTable("catalog_items");

        builder.HasKey(i => i.ItemId);

        builder.Property(i => i.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(i => i.Name).IsUnique();
    }
}
