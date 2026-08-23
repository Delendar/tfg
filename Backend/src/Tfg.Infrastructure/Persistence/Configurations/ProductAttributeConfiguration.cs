using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="ProductAttribute"/> con la tabla
/// <c>product_attributes</c>.
/// </summary>
public class ProductAttributeConfiguration : IEntityTypeConfiguration<ProductAttribute>
{
    public void Configure(EntityTypeBuilder<ProductAttribute> builder)
    {
        builder.ToTable("product_attributes");

        builder.HasKey(a => a.AttributeKey);

        builder.Property(a => a.AttributeKey)
            .HasMaxLength(30);

        builder.Property(a => a.IsRestrictive)
            .IsRequired()
            .HasDefaultValue(false);
    }
}
