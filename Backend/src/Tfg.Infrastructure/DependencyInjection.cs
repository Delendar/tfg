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

        // Npgsql 9 exige un opt-in explícito para serializar tipos arbitrarios
        // a jsonb; sin él, el Dictionary<string, string> de Attributes lanza
        // NotSupportedException al guardar. EnableDynamicJson vive en el
        // constructor del origen de datos, y ConfigureDataSource es el enganche
        // que EF Core ofrece para llegar hasta él.
        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql
                .ConfigureDataSource(dataSource => dataSource.EnableDynamicJson()))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        return services;
    }
}
