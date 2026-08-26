using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Tfg.Application.Common.Interfaces;
using Tfg.Domain.Sessions;
using Tfg.Infrastructure.Identity;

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

    /// <summary>
    /// El camino positivo: un token emitido por el propio sistema tiene que ser aceptado
    /// por el validador, y el sid tiene que llegar legible (RN-20.5, condición 5). Es la
    /// única prueba que distingue una cadena bien configurada de una rota, porque un 401
    /// sale igual en los dos casos.
    /// </summary>
    [Fact]
    public async Task WhoAmI_WithValidToken_ReturnsTheTokenSid_RN_20_5()
    {
        var tokenService = factory.Services.GetRequiredService<ITokenService>();
        var token = tokenService.CreateAccessToken(new Session { SessionId = 42, UserId = 7 });

        var body = await GetWhoAmIAsync(token, HttpStatusCode.OK);

        Assert.Equal("7", body.GetProperty("sub").GetString());
        Assert.Equal("42", body.GetProperty("sid").GetString());
    }

    /// <summary>
    /// Un token cuyo exp ya pasó debe rechazarse (RN-20.3, condición 1). El reloj se fija
    /// dos minutos después de la caducidad del token: dentro de la tolerancia de cinco
    /// minutos que trae ASP.NET Core por omisión, que lo daría por válido, y fuera de una
    /// tolerancia de cero, que lo rechaza. Así la prueba falla si <c>ClockSkew</c> deja de
    /// ser cero, que es justo lo que tiene que demostrar.
    /// </summary>
    [Fact]
    public async Task WhoAmI_WithExpiredToken_Returns401_RN_20_3()
    {
        var options = factory.Services.GetRequiredService<IOptions<JwtOptions>>();
        var pastClock = new FixedTimeProvider(DateTimeOffset.UtcNow.AddMinutes(-17));
        var expiredService = new JwtTokenService(options, pastClock);

        var token = expiredService.CreateAccessToken(new Session { SessionId = 42, UserId = 7 });

        var body = await GetWhoAmIAsync(token, HttpStatusCode.Unauthorized);

        Assert.Equal("ERROR_UNAUTHENTICATED", body.GetProperty("code").GetString());
    }

    /// <summary>Llama al endpoint con el token dado y comprueba el código de estado.</summary>
    /// <param name="token">JWT que va en la cabecera <c>Authorization</c>.</param>
    /// <param name="expected">Código de estado que se espera.</param>
    /// <returns>El cuerpo de la respuesta, ya deserializado.</returns>
    private async Task<JsonElement> GetWhoAmIAsync(string token, HttpStatusCode expected)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(
            new Uri("/api/diagnostics/whoami", UriKind.Relative));

        Assert.Equal(expected, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
