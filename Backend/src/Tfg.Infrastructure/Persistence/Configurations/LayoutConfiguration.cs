using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Layouts;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Layout"/> con la tabla <c>layouts</c>.
/// </summary>
public class LayoutConfiguration : IEntityTypeConfiguration<Layout>
{
    public void Configure(EntityTypeBuilder<Layout> builder)
    {
        builder.ToTable("layouts", t =>
        {
            t.HasCheckConstraint("ck_layouts_grid_cols_positive", "grid_cols > 0");
            t.HasCheckConstraint("ck_layouts_grid_rows_positive", "grid_rows > 0");
        });

        builder.HasKey(l => l.LayoutId);

        builder.Property(l => l.Name)
            .HasMaxLength(100)
            .HasDefaultValue("Plano sin título")
            .IsRequired();

        builder.Property(l => l.Description).HasMaxLength(500);

        // Única excepción de EC-20.12 en el esquema, y difieren de verdad: en C#
        // un miembro no puede llamarse igual que su tipo contenedor (CS0542), así
        // que la propiedad es LayoutJson y la columna sigue siendo `layout`.
        // El DEFAULT protege las inserciones en SQL crudo, que no pasan por EF
        // Core, y sostiene el patrón «ID First»: la fila nace con el plano vacío.
        builder.Property(l => l.LayoutJson)
            .HasColumnName("layout")
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'[]'::jsonb")
            .IsRequired();

        builder.Property(l => l.GridCols)
            .IsRequired()
            .HasDefaultValue((short)12);

        builder.Property(l => l.GridRows)
            .IsRequired()
            .HasDefaultValue((short)12);

        builder.Property(l => l.CreationDate).IsRequired();
        builder.Property(l => l.UpdateDate).IsRequired();

        builder.Property(l => l.IsActive)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(l => l.IsPublished)
            .IsRequired()
            .HasDefaultValue(false);

        // RN-70.2: al borrarse la cuenta el plano se anonimiza, no se elimina.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(l => l.OwnerId)
            .OnDelete(DeleteBehavior.SetNull);

        // RN-30.4: borrar el original ni se impide ni arrastra a sus copias, que
        // son planos independientes con su propio autor.
        builder.HasOne<Layout>()
            .WithMany()
            .HasForeignKey(l => l.ForkedFromLayoutId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(l => l.OwnerId);

        // RN-30.3: la purga busca exactamente esta fila. Parcial, para dejar fuera
        // del índice todos los planos vivos, que son la inmensa mayoría.
        builder.HasIndex(l => l.CreationDate)
            .HasDatabaseName("ix_layouts_creation_date_inactive")
            .HasFilter("NOT is_active");
    }
}
