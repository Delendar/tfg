using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="CatalogTerm"/> con la tabla <c>catalog_terms</c>.
/// </summary>
public class CatalogTermConfiguration : IEntityTypeConfiguration<CatalogTerm>
{
    public void Configure(EntityTypeBuilder<CatalogTerm> builder)
    {
        builder.ToTable("catalog_terms");

        builder.HasKey(t => t.TermId);

        builder.Property(t => t.Label)
            .HasMaxLength(120)
            .IsRequired();

        // NOT NULL DEFAULT '{}' según arquitectura-de-datos.md: el DEFAULT
        // protege las inserciones en SQL crudo, que no pasan por EF Core.
        builder.Property(t => t.Attributes)
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'{}'")
            .IsRequired();

        builder.HasOne<CatalogItem>()
            .WithMany()
            .HasForeignKey(t => t.ItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => t.ItemId);
        builder.HasIndex(t => t.Label).IsUnique();

        // Autocompletado tolerante a erratas. Es un índice preventivo: con unos
        // cientos de filas el planificador no lo elegirá, pero es la única
        // consulta en camino interactivo y la tabla que más puede crecer.
        //
        // La sobrecarga con nombre es obligatoria aquí: HasIndex(x => x.Label)
        // sin nombre devolvería el índice único de la línea de arriba y lo
        // convertiría en GIN, en vez de crear un segundo índice.
        builder.HasIndex(t => t.Label, "ix_catalog_terms_label_trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops");
    }
}
