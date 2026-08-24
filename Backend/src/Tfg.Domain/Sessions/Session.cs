namespace Tfg.Domain.Sessions;

/// <summary>
/// Familia de sesión: un inicio de sesión, una fila. Se corresponde con la tabla
/// <c>sessions</c> descrita en <c>docs/arquitectura-de-datos.md</c>.
/// </summary>
/// <remarks>
/// No guarda el JWT de acceso: ese se verifica por firma y no toca la base de datos.
/// Lo único persistido es lo que hay que poder revocar (RN-20.3, RN-20.5). POCO sin
/// dependencias de EF Core: la correspondencia con la tabla se define en
/// <c>Tfg.Infrastructure/Persistence/Configurations/SessionConfiguration.cs</c>.
/// </remarks>
public class Session
{
    /// <summary>
    /// Identificador único autogenerado (<c>session_id</c>). No se expone al cliente.
    /// </summary>
    public int SessionId { get; set; }

    /// <summary>Usuario dueño de la sesión.</summary>
    public int UserId { get; set; }

    /// <summary>Momento del inicio de sesión; origen del tope absoluto.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Tope absoluto de la familia: <see cref="CreatedAt"/> más 30 días (RN-20.3).
    /// Se materializa en vez de calcularse, para que un cambio de política no altere
    /// retroactivamente las sesiones ya abiertas.
    /// </summary>
    public DateTimeOffset AbsoluteExpiresAt { get; set; }

    /// <summary>Momento de la revocación. Nulo mientras la sesión siga viva (RN-20.5).</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Motivo de la revocación. Nulo mientras la sesión siga viva (RN-20.5).</summary>
    public SessionRevocationReason? RevokedReason { get; set; }
}
