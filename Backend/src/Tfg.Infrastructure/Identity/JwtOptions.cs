using System.ComponentModel.DataAnnotations;

namespace Tfg.Infrastructure.Identity;

/// <summary>
/// Parámetros de la sesión y del JWT de acceso, enlazados desde la sección <c>Jwt</c>
/// de la configuración (RN-20.3, RN-SEG-02).
/// </summary>
/// <remarks>
/// Se validan al arrancar, con <c>ValidateOnStart()</c>: si falta el secreto o es demasiado
/// corto, la aplicación no llega a atender ninguna petición. Es deliberado, porque una clave
/// corta hace fallar a <c>SymmetricSecurityKey</c> en la primera petición autenticada, con un
/// mensaje que no menciona la configuración por ninguna parte.
/// </remarks>
public sealed class JwtOptions
{
    /// <summary>Nombre de la sección de configuración que se enlaza a este tipo.</summary>
    public const string SectionName = "Jwt";

    /// <summary>
    /// Clave de firma HMAC-SHA256. Solo en user-secrets o en variable de entorno, nunca en
    /// <c>appsettings.json</c>. HMAC-SHA256 exige una clave de 256 bits: de ahí el mínimo
    /// de 32 caracteres.
    /// </summary>
    [Required]
    [MinLength(32)]
    public string Secret { get; init; } = string.Empty;

    /// <summary>Emisor: se escribe en el claim <c>iss</c> y se valida al recibir.</summary>
    [Required]
    public string Issuer { get; init; } = string.Empty;

    /// <summary>Audiencia: se escribe en el claim <c>aud</c> y se valida al recibir.</summary>
    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Vida del JWT de acceso, en minutos (RN-20.3, condición 1).</summary>
    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; } = 15;

    /// <summary>Vida deslizante del token de refresco, en días (RN-20.3, condición 3).</summary>
    [Range(1, 30)]
    public int RefreshTokenDays { get; init; } = 7;

    /// <summary>Tope absoluto de la familia de sesión, en días (RN-20.3, condición 2).</summary>
    [Range(1, 365)]
    public int SessionDays { get; init; } = 30;
}
