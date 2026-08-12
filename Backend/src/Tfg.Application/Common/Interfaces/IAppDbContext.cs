using Microsoft.EntityFrameworkCore;
using Tfg.Domain.Users;

namespace Tfg.Application.Common.Interfaces;

/// <summary>
/// Acceso a datos empleado por los casos de uso. Evita definir un repositorio
/// genérico: las consultas complejas se añaden en
/// <c>Tfg.Infrastructure/Persistence/Queries/</c>.
/// </summary>
public interface IAppDbContext
{
    /// <summary>Tabla <c>users</c>.</summary>
    DbSet<User> Users { get; }

    /// <summary>Confirma los cambios pendientes en la unidad de trabajo.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
