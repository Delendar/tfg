using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.PointsOfSale;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Poi"/> con la tabla <c>pois</c>.
/// </summary>
public class PoiConfiguration : IEntityTypeConfiguration<Poi>
{
    public void Configure(EntityTypeBuilder<Poi> builder)
    {
        builder.ToTable("pois", t =>
        {
            // «Se prevendrá que haya entradas vacías»: si el usuario no localiza
            // el punto de venta en el mapa, tiene que escribir la dirección a mano.
            t.HasCheckConstraint(
                "ck_pois_place_id_or_address",
                "place_id IS NOT NULL OR full_address IS NOT NULL");

            // Media coordenada no es una coordenada.
            t.HasCheckConstraint(
                "ck_pois_coordinates_complete",
                "(latitude IS NULL) = (longitude IS NULL)");

            t.HasCheckConstraint(
                "ck_pois_latitude_range",
                "latitude IS NULL OR (latitude BETWEEN -90 AND 90)");

            t.HasCheckConstraint(
                "ck_pois_longitude_range",
                "longitude IS NULL OR (longitude BETWEEN -180 AND 180)");
        });

        builder.HasKey(p => p.PoiId);

        builder.Property(p => p.PlaceId).HasMaxLength(100);

        builder.Property(p => p.DisplayName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.FullAddress).HasMaxLength(200);
        builder.Property(p => p.StreetName).HasMaxLength(150);
        builder.Property(p => p.StreetNumber).HasMaxLength(20);
        builder.Property(p => p.Apartment).HasMaxLength(20);
        builder.Property(p => p.CityLocality).HasMaxLength(100);
        builder.Property(p => p.StateProvince).HasMaxLength(100);

        // char(5): cinco dígitos con los ceros a la izquierda significativos.
        builder.Property(p => p.PostalCode)
            .HasMaxLength(5)
            .IsFixedLength();

        // SET NULL: el local sigue existiendo aunque se retire la cadena del
        // scraping.
        builder.HasOne<Site>()
            .WithMany()
            .HasForeignKey(p => p.SiteId)
            .OnDelete(DeleteBehavior.SetNull);

        // En PostgreSQL un índice UNIQUE admite varios NULL, así que los POIs
        // personalizados conviven sin chocar entre sí y no hace falta filtrarlo.
        builder.HasIndex(p => p.PlaceId).IsUnique();

        builder.HasIndex(p => p.SiteId);
    }
}
