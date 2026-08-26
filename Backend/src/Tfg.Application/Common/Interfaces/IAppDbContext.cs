using Microsoft.EntityFrameworkCore;
using Tfg.Domain.Sessions;
using Tfg.Domain.Users;

namespace Tfg.Application.Common.Interfaces;

/// <summary>
/// Acceso a datos empleado por los casos de uso. Evita definir un repositorio
/// genérico: las consultas complejas se añaden en
/// <c>Tfg.Infrastructure/Persistence/Queries/</c>.
/// </summary>
/// <remarks>
/// Esta interfaz es el inventario de lo que la lógica de negocio toca de verdad: cada
/// épica añade los <c>DbSet</c> que consume y ninguno más. <c>AppDbContext</c> expone
/// las dieciocho tablas; aquí solo aparecen las que alguien usa.
/// </remarks>
public interface IAppDbContext
{
    /// <summary>Tabla <c>users</c>.</summary>
    DbSet<User> Users { get; }

    /// <summary>Tabla <c>sessions</c>: familias de sesión (RN-20.3, RN-20.5).</summary>
    DbSet<Session> Sessions { get; }

    /// <summary>Tabla <c>refresh_tokens</c>: cadena de rotación de cada familia (RN-20.4).</summary>
    DbSet<RefreshToken> RefreshTokens { get; }

    /// <summary>Confirma los cambios pendientes en la unidad de trabajo.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
