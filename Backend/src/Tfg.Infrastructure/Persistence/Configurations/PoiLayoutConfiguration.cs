using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Layouts;
using Tfg.Domain.PointsOfSale;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="PoiLayout"/> con la tabla <c>poi_layouts</c>.
/// </summary>
public class PoiLayoutConfiguration : IEntityTypeConfiguration<PoiLayout>
{
    public void Configure(EntityTypeBuilder<PoiLayout> builder)
    {
        // RN-40.2: convierte en error inmediato lo que sería una deriva
        // silenciosa del contador.
        builder.ToTable("poi_layouts", t => t.HasCheckConstraint(
            "ck_poi_layouts_num_upvotes_non_negative",
            "num_upvotes >= 0"));

        builder.HasKey(pl => pl.PoiLayoutId);

        builder.Property(pl => pl.NumUpvotes)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(pl => pl.LinkedAt).IsRequired();

        // La vinculación no significa nada sin sus dos extremos.
        builder.HasOne<Layout>()
            .WithMany()
            .HasForeignKey(pl => pl.LayoutId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Poi>()
            .WithMany()
            .HasForeignKey(pl => pl.PoiId)
            .OnDelete(DeleteBehavior.Cascade);

        // RN-40.1: un par plano-POI se vincula una sola vez. Su prefijo layout_id
        // sirve además el sentido inverso y la comprobación de RN-30.5, así que
        // no hace falta un índice aparte sobre esa columna.
        builder.HasIndex(pl => new { pl.LayoutId, pl.PoiId }).IsUnique();

        // La consulta principal del subsistema: los planos de un POI ordenados por
        // valoración. El índice la sirve entera, sin ordenación en memoria.
        builder.HasIndex(pl => new { pl.PoiId, pl.NumUpvotes })
            .IsDescending(false, true);
    }
}
