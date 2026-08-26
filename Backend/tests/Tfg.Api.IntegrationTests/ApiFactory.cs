using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Tfg.Api.IntegrationTests;

/// <summary>
/// Arranca la API en memoria para las pruebas de integración.
/// </summary>
/// <remarks>
/// El entorno es <c>Testing</c> para que no se ejecute el bloque de <c>IsDevelopment()</c>
/// de <c>Program.cs</c>, que siembra el catálogo y sí exigiría una base de datos. La cadena
/// de conexión es sintética a propósito: EF Core no abre la conexión hasta la primera
/// consulta, y ninguna prueba de F0 hace ninguna. Contra qué base de datos correrán las
/// pruebas se decide en F1, con CU-01, que es la primera tarjeta que escribe filas.
/// </remarks>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Secreto de firma de las pruebas. Treinta y tres caracteres: <c>JwtOptions</c> exige 32.
    /// </summary>
    public const string JwtSecret = "clave-de-pruebas-de-32-caracteres";

    /// <summary>Cadena de conexión sintética; ninguna prueba de F0 llega a abrirla.</summary>
    private const string ConnectionString =
        "Host=localhost;Database=tfg_sin_uso;Username=tfg;Password=tfg";

    /// <remarks>
    /// La configuración entra por variables de entorno y no por
    /// <c>ConfigureAppConfiguration</c>, y no es una preferencia de estilo. Con el modelo
    /// de alojamiento mínimo, <c>Program.cs</c> lee <c>builder.Configuration</c> —dentro de
    /// <c>AddInfrastructure</c>— mientras se ejecuta el propio <c>Main</c>, es decir
    /// **antes** de que <c>WebApplicationFactory</c> aplique sus fuentes, que solo se
    /// añaden al construir el host. Una cadena de conexión puesta por ahí llega tarde y
    /// <c>AddInfrastructure</c> lanza. Las variables de entorno, en cambio, ya las lee
    /// <c>WebApplication.CreateBuilder</c>. Y los user-secrets no sirven de sustituto,
    /// porque solo se cargan cuando el entorno es Development.
    /// </remarks>
    static ApiFactory()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection", ConnectionString);
        Environment.SetEnvironmentVariable("Jwt__Secret", JwtSecret);
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Redundante con la variable de entorno a propósito: aquella gobierna la fase de
        // CreateBuilder y esta el host ya construido, que es de donde sale app.Environment.
        builder.UseEnvironment("Testing");
    }
}
