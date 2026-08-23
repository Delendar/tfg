using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.ShoppingLists;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="ShoppingList"/> con la tabla <c>shopping_lists</c>.
/// </summary>
public class ShoppingListConfiguration : IEntityTypeConfiguration<ShoppingList>
{
    public void Configure(EntityTypeBuilder<ShoppingList> builder)
    {
        builder.ToTable("shopping_lists");

        builder.HasKey(l => l.ListId);

        builder.Property(l => l.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(l => l.CreationDate).IsRequired();

        builder.Property(l => l.NumItems)
            .IsRequired()
            .HasDefaultValue((short)0);

        // RN-70.2: al borrarse la cuenta la lista se anonimiza, no se elimina.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(l => l.UserId);
    }
}
