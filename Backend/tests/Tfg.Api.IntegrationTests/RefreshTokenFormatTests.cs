using Microsoft.Extensions.Options;
using Tfg.Infrastructure.Identity;

namespace Tfg.Api.IntegrationTests;

/// <summary>
/// Formato del token de refresco. Obligatorias por EC-60.1 punto 3: serialización de un
/// formato externo. Viven aquí porque no hay proyecto de pruebas de Tfg.Infrastructure y
/// EC-60.1 manda su código a este.
/// </summary>
public sealed class RefreshTokenFormatTests
{
    /// <summary>RN-SEG-02 §1: 32 bytes de un CSPRNG en Base64Url dan 43 caracteres.</summary>
    [Fact]
    public void CreateRefreshToken_ProducesA43CharBase64UrlSecret_RN_SEG_02()
    {
        var issued = CreateService().CreateRefreshToken();

        Assert.Equal(43, issued.Secret.Length);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", issued.Secret);
    }

    /// <summary>RN-SEG-02 §2.1: SHA-256 en hexadecimal minúsculo, 64 caracteres exactos.</summary>
    [Fact]
    public void CreateRefreshToken_ProducesA64CharLowercaseHexHash_RN_SEG_02()
    {
        var issued = CreateService().CreateRefreshToken();

        Assert.Equal(64, issued.Hash.Length);
        Assert.Matches("^[0-9a-f]{64}$", issued.Hash);
    }

    /// <summary>
    /// RN-SEG-02 §2.1 y RN-20.4 condición 1: lo que se hashea es la cadena Base64Url que
    /// recibe el cliente, no los bytes crudos. Si emisión y canje discrepasen en esto,
    /// ningún refresco casaría jamás y el síntoma no apuntaría a la causa.
    /// </summary>
    [Fact]
    public void HashRefreshToken_MatchesTheHashOfTheIssuedSecret_RN_SEG_02()
    {
        var service = CreateService();

        var issued = service.CreateRefreshToken();

        Assert.Equal(issued.Hash, service.HashRefreshToken(issued.Secret));
    }

    /// <summary>RN-SEG-02 §1.3: cada emisión genera un secreto nuevo.</summary>
    [Fact]
    public void CreateRefreshToken_NeverRepeatsTheSecret_RN_SEG_02()
    {
        var service = CreateService();

        var first = service.CreateRefreshToken();
        var second = service.CreateRefreshToken();

        Assert.NotEqual(first.Secret, second.Secret);
        Assert.NotEqual(first.Hash, second.Hash);
    }

    /// <summary>Servicio con opciones mínimas: el token de refresco no usa ni emisor ni vidas.</summary>
    private static JwtTokenService CreateService() => new(
        Options.Create(new JwtOptions
        {
            Secret = ApiFactory.JwtSecret,
            Issuer = "tfg-api",
            Audience = "tfg-web",
        }),
        TimeProvider.System);
}
