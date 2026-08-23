using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;
using Tfg.Domain.ShoppingLists;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="ShoppingListItem"/> con la tabla
/// <c>shopping_list_items</c>.
/// </summary>
public class ShoppingListItemConfiguration : IEntityTypeConfiguration<ShoppingListItem>
{
    public void Configure(EntityTypeBuilder<ShoppingListItem> builder)
    {
        builder.ToTable("shopping_list_items", t => t.HasCheckConstraint(
            "ck_shopping_list_items_term_or_custom_name",
            "(term_id IS NULL) <> (custom_name IS NULL)"));

        builder.HasKey(i => i.ListItemId);

        builder.Property(i => i.CustomName).HasMaxLength(100);

        builder.Property(i => i.Quantity)
            .IsRequired()
            .HasDefaultValue((short)1);

        builder.Property(i => i.IsBought)
            .IsRequired()
            .HasDefaultValue(false);

        // RN-70.3: los ítems acompañan a la lista cuando esta se elimina
        // físicamente por no aportar nada al recomendador.
        builder.HasOne<ShoppingList>()
            .WithMany()
            .HasForeignKey(i => i.ListId)
            .OnDelete(DeleteBehavior.Cascade);

        // RESTRICT para que un retoque del sembrador no borre un término que
        // alguien tiene en su lista.
        builder.HasOne<CatalogTerm>()
            .WithMany()
            .HasForeignKey(i => i.TermId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => i.ListId);
    }
}
