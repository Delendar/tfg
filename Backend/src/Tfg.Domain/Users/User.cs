namespace Tfg.Domain.Users;

/// <summary>
/// Usuario registrado del sistema. Se corresponde con la tabla <c>users</c>
/// descrita en <c>Documentacion/arquitectura-de-datos.md</c>.
/// </summary>
/// <remarks>
/// POCO sin dependencias de EF Core: la correspondencia con la tabla se define
/// en <c>Tfg.Infrastructure/Persistence/Configurations/UserConfiguration.cs</c>.
/// </remarks>
public class User
{
    /// <summary>Identificador único autogenerado (<c>user_id</c>).</summary>
    public int UserId { get; set; }

    /// <summary>Correo electrónico, único en el sistema.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Nombre de usuario, único en el sistema.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Hash de la contraseña en formato PHC, generado conforme a RN-SEG-01.
    /// Nunca contiene la contraseña en claro.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Indica si la cuenta ha verificado su correo electrónico.</summary>
    public bool IsVerified { get; set; }
}
