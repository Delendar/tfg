namespace Tfg.Application.Common.Interfaces;

/// <summary>
/// Puerto para el hashing y la verificación de contraseñas.
/// La implementación reside en <c>Tfg.Infrastructure.Identity</c> y debe cumplir
/// la regla de negocio RN-SEG-01 (Hashing de contraseñas).
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Genera el hash irreversible de una contraseña en claro.
    /// </summary>
    /// <param name="password">Contraseña en texto plano.</param>
    /// <returns>
    /// Cadena en Formato Estándar Criptográfico PHC, apta para almacenarse
    /// en la columna <c>users.password_hash</c>.
    /// </returns>
    string Hash(string password);

    /// <summary>
    /// Comprueba si una contraseña en claro se corresponde con un hash almacenado.
    /// </summary>
    /// <param name="password">Contraseña en texto plano introducida por el usuario.</param>
    /// <param name="passwordHash">Hash recuperado de la base de datos, en formato PHC.</param>
    /// <returns><c>true</c> si la contraseña coincide; <c>false</c> en caso contrario.</returns>
    bool Verify(string password, string passwordHash);
}
