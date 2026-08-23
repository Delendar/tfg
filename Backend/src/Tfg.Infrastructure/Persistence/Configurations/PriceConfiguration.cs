using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Pricing;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Price"/> con la tabla <c>prices</c>.
/// </summary>
public class PriceConfiguration : IEntityTypeConfiguration<Price>
{
    public void Configure(EntityTypeBuilder<Price> builder)
    {
        builder.ToTable("prices");

        builder.HasKey(p => p.PriceId);

        // La propiedad no puede llamarse Price porque la clase ya se llama así;
        // la columna sí, según el diseño de datos.
        builder.Property(p => p.Amount)
            .HasColumnName("price")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(p => p.PricePerUnit).HasPrecision(10, 4);

        builder.Property(p => p.ScrapedAt).IsRequired();

        builder.HasOne<SiteProduct>()
            .WithMany()
            .HasForeignKey(p => p.SiteProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.SiteProductId, p.ScrapedAt })
            .IsDescending(false, true);
    }
}
