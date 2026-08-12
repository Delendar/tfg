using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tfg.Application.Common.Interfaces;
using Tfg.Infrastructure.Identity;
using Tfg.Infrastructure.Persistence;

namespace Tfg.Infrastructure;

/// <summary>
/// Registro de las implementaciones de infraestructura. Es el único punto por el
/// que <c>Tfg.Api</c> conoce este ensamblado.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta la cadena de conexión 'ConnectionStrings:DefaultConnection'. "
                + "En desarrollo se define con 'dotnet user-secrets set'.");
        }

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();

        return services;
    }
}
