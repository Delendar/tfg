using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.PointsOfSale;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="UserSite"/> con la tabla <c>user_sites</c>.
/// </summary>
public class UserSiteConfiguration : IEntityTypeConfiguration<UserSite>
{
    public void Configure(EntityTypeBuilder<UserSite> builder)
    {
        builder.ToTable("user_sites");

        builder.HasKey(us => new { us.UserId, us.SiteId });

        // RN-70.2: la suscripción es dato personal sin uso estadístico, así que
        // se elimina con la cuenta.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(us => us.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Site>()
            .WithMany()
            .HasForeignKey(us => us.SiteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(us => us.SiteId);
    }
}
