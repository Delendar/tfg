using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Sessions;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="RefreshToken"/> con la tabla <c>refresh_tokens</c>.
/// </summary>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(t => t.TokenId);

        // RN-SEG-02: SHA-256 hexadecimal, 64 caracteres exactos.
        builder.Property(t => t.TokenHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.ExpiresAt).IsRequired();

        // Los tokens acompañan a su familia cuando esta se purga (RN-70.4) o se borra la
        // cuenta (RN-70.2).
        builder.HasOne<Session>()
            .WithMany()
            .HasForeignKey(t => t.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Clave de búsqueda del refresco (RN-20.4) y garantía de que no hay colisiones.
        // El hash es determinista justamente para poder indexarse: ver RN-SEG-02.
        builder.HasIndex(t => t.TokenHash).IsUnique();
    }
}
