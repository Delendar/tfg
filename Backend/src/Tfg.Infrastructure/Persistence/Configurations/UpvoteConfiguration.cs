using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Layouts;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Upvote"/> con la tabla <c>upvotes</c>.
/// </summary>
public class UpvoteConfiguration : IEntityTypeConfiguration<Upvote>
{
    public void Configure(EntityTypeBuilder<Upvote> builder)
    {
        builder.ToTable("upvotes");

        // RN-40.2: la PK compuesta es lo que garantiza un voto por usuario y par.
        // El orden pone user_id de prefijo, que es lo que necesitan «todos los
        // votos de un usuario» y el decremento en bloque del borrado de cuenta.
        builder.HasKey(u => new { u.UserId, u.PoiLayoutId });

        builder.Property(u => u.CreatedAt).IsRequired();

        // RN-70.2: el voto es una opinión atribuida a una persona y se elimina con
        // la cuenta. El manejador los borra explícitamente antes que al usuario,
        // para poder decrementar los contadores; este CASCADE es la red de
        // seguridad que no debería llegar a dispararse.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(u => u.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Sin vinculación no hay nada que valorar.
        builder.HasOne<PoiLayout>()
            .WithMany()
            .HasForeignKey(u => u.PoiLayoutId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(u => u.PoiLayoutId);
    }
}
