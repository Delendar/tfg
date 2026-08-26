using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Tfg.Application.Common.Interfaces;
using Tfg.Application.Common.Models;
using Tfg.Domain.Sessions;

namespace Tfg.Infrastructure.Identity;

/// <summary>
/// Implementación de <see cref="ITokenService"/> con HMAC-SHA256 para el JWT y SHA-256
/// para el token de refresco, conforme a RN-20.3 y RN-SEG-02.
/// </summary>
/// <remarks>
/// El hash del token de refresco se calcula sobre la <b>cadena Base64Url</b> que recibe el
/// cliente, no sobre los 32 bytes crudos. Es lo que exige RN-20.4 condición 1: en el canje
/// llega una cadena, no bytes. Si la emisión hasheara los bytes, ningún refresco casaría
/// nunca y el síntoma —ERROR_REFRESH_FAILED siempre, con la tabla aparentemente correcta—
/// no apuntaría a la causa por ninguna parte.
///
/// El hash es rápido y sin salt a propósito: la columna es la clave de búsqueda y tiene
/// índice UNIQUE, de modo que tiene que ser determinista. RN-SEG-02 explica por qué aquí
/// no se usa Argon2id, a diferencia de las contraseñas (RN-SEG-01).
/// </remarks>
/// <param name="options">Parámetros de sesión y JWT, validados al arrancar.</param>
/// <param name="clock">Reloj inyectado (EC-40.8).</param>
public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock)
    : ITokenService
{
    /// <summary>Tamaño del secreto en bytes. RN-SEG-02 §1.1.</summary>
    private const int SecretSize = 32;

    /// <summary>El manejador no guarda estado y es seguro entre hilos.</summary>
    private static readonly JsonWebTokenHandler Handler = new();

    private readonly JwtOptions _options = options.Value;

    /// <inheritdoc />
    public string CreateAccessToken(Session session)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,

            // RN-20.3, condición 1: el JWT de acceso caduca a los quince minutos y no
            // se persiste; se verifica por firma.
            Expires = now.AddMinutes(_options.AccessTokenMinutes),

            Claims = new Dictionary<string, object>
            {
                ["sub"] = session.UserId.ToString(CultureInfo.InvariantCulture),

                // RN-20.5, condición 5: identifica «la sesión actual» para CU-03 y CU-04.
                ["sid"] = session.SessionId.ToString(CultureInfo.InvariantCulture),
            },

            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        };

        return Handler.CreateToken(descriptor);
    }

    /// <inheritdoc />
    public IssuedRefreshToken CreateRefreshToken()
    {
        var secret = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(SecretSize));

        return new IssuedRefreshToken(secret, HashRefreshToken(secret));
    }

    /// <inheritdoc />
    public string HashRefreshToken(string secret)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
    }
}
