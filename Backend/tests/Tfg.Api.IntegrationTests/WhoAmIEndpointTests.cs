using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tfg.Api.IntegrationTests;

/// <summary>
/// Pruebas de la cadena de autenticación de punta a punta, sobre el endpoint de
/// diagnóstico <c>GET /api/diagnostics/whoami</c>.
/// </summary>
/// <param name="factory">Arranque de la API en memoria, compartido por la clase.</param>
public sealed class WhoAmIEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>
    /// Sin token, el reto de JWT Bearer debe devolver 401 con cuerpo, no un 401 vacío
    /// (EC-50.1). Es también la prueba de que UseAuthentication() está en el pipeline.
    /// </summary>
    [Fact]
    public async Task WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(
            new Uri("/api/diagnostics/whoami", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(401, problem.GetProperty("status").GetInt32());
        Assert.Equal("ERROR_UNAUTHENTICATED", problem.GetProperty("code").GetString());
    }
}
