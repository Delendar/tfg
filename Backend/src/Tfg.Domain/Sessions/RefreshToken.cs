namespace Tfg.Domain.Sessions;

/// <summary>
/// Un eslabón de la cadena de rotación de una <see cref="Session"/>. Se corresponde
/// con la tabla <c>refresh_tokens</c>.
/// </summary>
/// <remarks>
/// Un token se canjea una sola vez y emite a su sucesor (RN-20.4). Los canjeados no se
/// borran, se marcan con <see cref="UsedAt"/>: borrarlos destruiría la evidencia que hace
/// posible detectar el reuso, porque un token borrado y uno que nunca existió son
/// indistinguibles.
/// </remarks>
public class RefreshToken
{
    /// <summary>
    /// Identificador único autogenerado (<c>token_id</c>). No se expone al cliente.
    /// </summary>
    public int TokenId { get; set; }

    /// <summary>Familia a la que pertenece el token.</summary>
    public int SessionId { get; set; }

    /// <summary>
    /// SHA-256 hexadecimal del secreto, 64 caracteres (RN-SEG-02). Nunca contiene el
    /// secreto en claro, que solo existe en la respuesta que se devuelve al cliente.
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Momento de emisión.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Caducidad: <see cref="CreatedAt"/> más 7 días, recortado al
    /// <see cref="Session.AbsoluteExpiresAt"/> de su familia (RN-20.3). Un token nunca
    /// sobrevive a su familia.
    /// </summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>
    /// Momento del canje; nulo mientras no se haya usado. Es el mecanismo entero de
    /// detección de reuso (RN-20.4).
    /// </summary>
    public DateTimeOffset? UsedAt { get; set; }
}
