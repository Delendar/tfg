using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;
using Tfg.Domain.PointsOfSale;
using Tfg.Domain.Pricing;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="SiteProduct"/> con la tabla <c>site_products</c>.
/// </summary>
public class SiteProductConfiguration : IEntityTypeConfiguration<SiteProduct>
{
    public void Configure(EntityTypeBuilder<SiteProduct> builder)
    {
        builder.ToTable("site_products");

        builder.HasKey(p => p.SiteProductId);

        builder.Property(p => p.RawName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.Brand).HasMaxLength(80);

        // NOT NULL DEFAULT '{}' según arquitectura-de-datos.md: el DEFAULT
        // protege las inserciones en SQL crudo, que no pasan por EF Core.
        builder.Property(p => p.Attributes)
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'{}'")
            .IsRequired();

        builder.Property(p => p.NetContent).HasPrecision(8, 3);
        builder.Property(p => p.Unit).HasMaxLength(5);
        builder.Property(p => p.Gtin).HasMaxLength(14);
        builder.Property(p => p.Url).HasMaxLength(500);
        builder.Property(p => p.ExternalId).HasMaxLength(100);

        builder.Property(p => p.MatchStatus).IsRequired();
        builder.Property(p => p.LastSeenAt).IsRequired();

        builder.Property(p => p.CurrentPrice).HasPrecision(10, 2);
        builder.Property(p => p.CurrentPricePerUnit).HasPrecision(10, 4);

        // RESTRICT y no CASCADE: borrar un sitio arrastraría sus ofertas y, con
        // ellas, todo su histórico de precios. El dato crudo no se descarta,
        // así que retirar una cadena tiene que ser una decisión explícita.
        builder.HasOne<Site>()
            .WithMany()
            .HasForeignKey(p => p.SiteId)
            .OnDelete(DeleteBehavior.Restrict);

        // El emparejamiento se deshace, no arrastra la oferta: el dato crudo se
        // conserva siempre.
        builder.HasOne<CatalogItem>()
            .WithMany()
            .HasForeignKey(p => p.ItemId)
            .OnDelete(DeleteBehavior.SetNull);

        // Reencuentra la fila en cada pasada de scraping sin duplicarla. Parcial
        // porque no todos los sitios publican un identificador de producto.
        builder.HasIndex(p => new { p.SiteId, p.ExternalId })
            .IsUnique()
            .HasFilter("external_id IS NOT NULL");

        // Por aquí entra el escaneo de precios. Sin nombre nuevo, esta llamada
        // reconfigura el índice que la convención ya crea para la clave ajena
        // de item_id en vez de añadir un segundo índice sobre la misma columna,
        // que es lo que se quiere: uno solo, y parcial.
        builder.HasIndex(p => p.ItemId)
            .HasDatabaseName("ix_site_products_item_id_matched")
            .HasFilter("match_status = 1");

        // Sostiene el filtro de atributos restrictivos (@>) del escaneo. Esta sí
        // es una tabla con volumen: aquí el GIN se amortiza.
        builder.HasIndex(p => p.Attributes).HasMethod("gin");
    }
}
