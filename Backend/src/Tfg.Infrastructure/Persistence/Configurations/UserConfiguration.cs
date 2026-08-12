using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="User"/> con la tabla <c>users</c>.
/// Los identificadores se traducen a <c>snake_case</c> automáticamente
/// mediante <c>EFCore.NamingConventions</c>; aquí solo se declaran tipos y restricciones.
/// </summary>
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(u => u.UserId);

        builder.Property(u => u.Email)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(u => u.Username)
            .HasMaxLength(50)
            .IsRequired();

        // 255 caracteres bastan para el formato PHC de RN-SEG-01 (~97 con los
        // parámetros actuales), dejando margen para endurecerlos en el futuro.
        builder.Property(u => u.PasswordHash)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(u => u.IsVerified)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.Username).IsUnique();
    }
}
