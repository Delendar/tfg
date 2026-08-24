using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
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
        // NotSupportedException al guardar. EnableDynamicJson solo existe en el
        // constructor del origen de datos, no en las opciones de EF Core, así
        // que el origen se construye aquí y se le pasa ya configurado.
        services.AddSingleton(_ =>
        {
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
            dataSourceBuilder.EnableDynamicJson();
            return dataSourceBuilder.Build();
        });

        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(sp.GetRequiredService<NpgsqlDataSource>())
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();

        return services;
    }
}
