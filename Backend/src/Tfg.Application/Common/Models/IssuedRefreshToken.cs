namespace Tfg.Application.Common.Models;

/// <summary>
/// Token de refresco recién emitido: el secreto que se entrega al cliente una sola vez y
/// el hash que se persiste (RN-SEG-02).
/// </summary>
/// <param name="Secret">
/// 32 bytes de un CSPRNG codificados en Base64Url, 43 caracteres. Es lo único que sale del
/// servidor por este canal.
/// </param>
/// <param name="Hash">
/// SHA-256 del secreto en hexadecimal minúsculo, 64 caracteres. Va a
/// <c>refresh_tokens.token_hash</c>.
/// </param>
/// <remarks>
/// Los dos valores viajan juntos, y no en dos llamadas separadas, para que sea imposible
/// almacenar el hash de un secreto distinto del que se envió.
/// </remarks>
public readonly record struct IssuedRefreshToken(string Secret, string Hash);
