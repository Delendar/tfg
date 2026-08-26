using Tfg.Application.Common.Models;
using Tfg.Domain.Sessions;

namespace Tfg.Application.Common.Interfaces;

/// <summary>
/// Puerto de emisión de las credenciales de una sesión. La implementación reside en
/// <c>Tfg.Infrastructure.Identity</c> y cumple RN-20.3 y RN-SEG-02.
/// </summary>
/// <remarks>
/// No escribe en base de datos: las filas de <c>sessions</c> y de <c>refresh_tokens</c> las
/// crea el manejador del caso de uso a través de <see cref="IAppDbContext"/>. Aquí solo hay
/// criptografía, lo que deja el puerto probable sin base de datos y sin dobles.
/// </remarks>
public interface ITokenService
{
    /// <summary>
    /// Emite el JWT de acceso de una sesión, con los claims <c>sub</c> y <c>sid</c>
    /// (RN-20.3 condición 1; RN-20.5 condición 5).
    /// </summary>
    /// <param name="session">Familia de sesión ya persistida, con su identificador asignado.</param>
    /// <returns>El JWT firmado, listo para la cabecera <c>Authorization</c>.</returns>
    string CreateAccessToken(Session session);

    /// <summary>Genera un secreto de refresco nuevo junto con su hash (RN-SEG-02).</summary>
    /// <returns>El par secreto-hash, que nunca se separa.</returns>
    IssuedRefreshToken CreateRefreshToken();

    /// <summary>
    /// Calcula el hash de un secreto presentado por el cliente, para localizar su fila en
    /// <c>refresh_tokens</c> (RN-20.4, condición 1).
    /// </summary>
    /// <param name="secret">Secreto en Base64Url, tal como lo envió el cliente.</param>
    /// <returns>SHA-256 en hexadecimal minúsculo, 64 caracteres.</returns>
    string HashRefreshToken(string secret);
}
