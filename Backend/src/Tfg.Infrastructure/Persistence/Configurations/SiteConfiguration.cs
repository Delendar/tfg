using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.PointsOfSale;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Site"/> con la tabla <c>sites</c>.
/// </summary>
public class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> builder)
    {
        builder.ToTable("sites");

        builder.HasKey(s => s.SiteId);

        builder.Property(s => s.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.Brand)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.CatalogUrl)
            .HasMaxLength(500)
            .IsRequired();

        builder.HasIndex(s => s.CatalogUrl).IsUnique();
    }
}
