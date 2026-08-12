using Microsoft.EntityFrameworkCore;
using Tfg.Application.Common.Interfaces;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence;

/// <summary>
/// Contexto de EF Core sobre PostgreSQL. Implementa <see cref="IAppDbContext"/>,
/// que es la única vista que la capa de aplicación tiene de la persistencia.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IAppDbContext
{
    /// <inheritdoc />
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Aplica todas las configuraciones de Persistence/Configurations/.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
