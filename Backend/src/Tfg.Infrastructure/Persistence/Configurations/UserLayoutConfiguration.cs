using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Layouts;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="UserLayout"/> con la tabla <c>user_layouts</c>.
/// </summary>
public class UserLayoutConfiguration : IEntityTypeConfiguration<UserLayout>
{
    public void Configure(EntityTypeBuilder<UserLayout> builder)
    {
        builder.ToTable("user_layouts");

        // El prefijo user_id sirve la consulta de [Tu Biblioteca] sin índice extra.
        builder.HasKey(ul => new { ul.UserId, ul.LayoutId });

        builder.Property(ul => ul.SavedAt).IsRequired();

        // RN-70.2: la referencia de biblioteca es dato personal sin uso
        // estadístico, así que se elimina con la cuenta.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(ul => ul.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Sin plano no hay nada a lo que referirse.
        builder.HasOne<Layout>()
            .WithMany()
            .HasForeignKey(ul => ul.LayoutId)
            .OnDelete(DeleteBehavior.Cascade);

        // RN-70.5: «qué usuarios tienen importado este plano» es la pregunta que
        // decide si un plano se borra o sobrevive.
        builder.HasIndex(ul => ul.LayoutId);
    }
}
