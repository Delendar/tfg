using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="CatalogTermSynonym"/> con la tabla
/// <c>catalog_term_synonyms</c>.
/// </summary>
public class CatalogTermSynonymConfiguration : IEntityTypeConfiguration<CatalogTermSynonym>
{
    public void Configure(EntityTypeBuilder<CatalogTermSynonym> builder)
    {
        builder.ToTable("catalog_term_synonyms");

        builder.HasKey(s => s.Synonym);

        builder.Property(s => s.Synonym)
            .HasMaxLength(120);

        builder.HasOne<CatalogTerm>()
            .WithMany()
            .HasForeignKey(s => s.TermId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.TermId);
    }
}
