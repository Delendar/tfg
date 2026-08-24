namespace Tfg.Domain.Sessions;

/// <summary>
/// Motivo por el que se revocó una familia de sesión (RN-20.5). Se persiste como
/// <c>smallint</c> en la columna <c>sessions.revoked_reason</c>.
/// </summary>
public enum SessionRevocationReason : short
{
    /// <summary>
    /// Cierre de sesión a petición del usuario (CU-03). Alcance: solo esta familia.
    /// </summary>
    Logout = 0,

    /// <summary>Se presentó un token ya canjeado (RN-20.4). Alcance: la familia entera.</summary>
    ReuseDetected = 1,

    /// <summary>
    /// Cambio de contraseña (CU-04). Alcance: todas las del usuario menos la actual.
    /// </summary>
    PasswordChanged = 2,
}
