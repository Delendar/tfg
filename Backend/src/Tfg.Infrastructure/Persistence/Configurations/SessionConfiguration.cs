using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Sessions;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Session"/> con la tabla <c>sessions</c>.
/// </summary>
public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("sessions");

        builder.HasKey(s => s.SessionId);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.AbsoluteExpiresAt).IsRequired();

        // RN-70.2: borrar la cuenta borra físicamente sus sesiones y, por el CASCADE de
        // refresh_tokens, también sus tokens. Aquí no se anonimiza nada: una sesión no
        // aporta al recomendador y es un dato personal puro.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Revocar o listar de una vez todas las sesiones de un usuario (RN-20.5, RN-70.2).
        builder.HasIndex(s => s.UserId);
    }
}
