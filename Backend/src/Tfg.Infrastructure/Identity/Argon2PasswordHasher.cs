using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Tfg.Application.Common.Interfaces;

namespace Tfg.Infrastructure.Identity;

/// <summary>
/// Implementación de <see cref="IPasswordHasher"/> con Argon2id, conforme a
/// RN-SEG-01 (Hashing de contraseñas).
/// </summary>
/// <remarks>
/// Adaptado de la utilidad <c>utiles/password-hasher</c> (diegofercri, MIT), que almacenaba
/// el resultado como <c>Base64(salt‖hash)</c>. Aquí se serializa en Formato Estándar
/// Criptográfico PHC porque así lo exige la especificación de persistencia de RN-SEG-01:
/// los parámetros viajan dentro de la propia cadena, de modo que un endurecimiento futuro
/// de los mismos no invalida los hashes ya almacenados.
/// </remarks>
public sealed class Argon2PasswordHasher : IPasswordHasher
{
    /// <summary>Identificador del algoritmo en la cadena PHC.</summary>
    private const string Algorithm = "argon2id";

    /// <summary>Versión de Argon2 implementada por Konscious (0x13 = 19).</summary>
    private const int Version = 19;

    /// <summary>Tamaño del salt en bytes. RN-SEG-01: mínimo 16.</summary>
    private const int SaltSize = 16;

    /// <summary>Tamaño del hash resultante en bytes.</summary>
    private const int HashSize = 32;

    /// <summary>Memoria en KiB empleada durante el cálculo. RN-SEG-01: mínimo 19 MB.</summary>
    private const int MemorySize = 19456;

    /// <summary>Número de pasadas sobre la memoria. RN-SEG-01: mínimo 2.</summary>
    private const int Iterations = 2;

    /// <summary>Número de hilos en paralelo. RN-SEG-01: mínimo 1.</summary>
    private const int DegreeOfParallelism = 1;

    /// <inheritdoc />
    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        // Salt aleatorio y único por contraseña (RN-SEG-01, uso de salt).
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = DeriveKey(password, salt, MemorySize, Iterations, DegreeOfParallelism, HashSize);

        var header = string.Create(
            CultureInfo.InvariantCulture,
            $"${Algorithm}$v={Version}$m={MemorySize},t={Iterations},p={DegreeOfParallelism}");

        return $"{header}${ToB64(salt)}${ToB64(hash)}";
    }

    /// <inheritdoc />
    public bool Verify(string password, string passwordHash)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(passwordHash);

        // Los parámetros y el salt se extraen de la cadena almacenada, no de las
        // constantes de esta clase: los hashes antiguos siguen siendo verificables.
        if (!TryParse(passwordHash, out var parameters))
        {
            return false;
        }

        var candidate = DeriveKey(
            password,
            parameters.Salt,
            parameters.MemorySize,
            parameters.Iterations,
            parameters.DegreeOfParallelism,
            parameters.Hash.Length);

        // Comparación en tiempo constante frente a ataques de temporización.
        return CryptographicOperations.FixedTimeEquals(parameters.Hash, candidate);
    }

    /// <summary>
    /// Aplica Argon2id sobre la contraseña con el salt y los parámetros indicados.
    /// </summary>
    private static byte[] DeriveKey(
        string password,
        byte[] salt,
        int memorySize,
        int iterations,
        int degreeOfParallelism,
        int hashSize)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = memorySize,
            Iterations = iterations,
            DegreeOfParallelism = degreeOfParallelism
        };
        return argon2.GetBytes(hashSize);
    }

    /// <summary>
    /// Descompone una cadena PHC en sus parámetros, salt y hash.
    /// </summary>
    /// <returns><c>false</c> si la cadena no tiene el formato esperado.</returns>
    private static bool TryParse(string encoded, out Argon2Parameters parameters)
    {
        parameters = default;

        // $argon2id$v=19$m=19456,t=2,p=1$<salt>$<hash>
        //   -> ["", "argon2id", "v=19", "m=...,t=...,p=...", salt, hash]
        var fields = encoded.Split('$');
        if (fields.Length != 6 || fields[0].Length != 0 || fields[1] != Algorithm)
        {
            return false;
        }

        if (!TryReadInt(fields[2], "v=", out var version) || version != Version)
        {
            return false;
        }

        var costs = fields[3].Split(',');
        if (costs.Length != 3
            || !TryReadInt(costs[0], "m=", out var memorySize)
            || !TryReadInt(costs[1], "t=", out var iterations)
            || !TryReadInt(costs[2], "p=", out var degreeOfParallelism))
        {
            return false;
        }

        if (!TryFromB64(fields[4], out var salt) || !TryFromB64(fields[5], out var hash))
        {
            return false;
        }

        parameters = new Argon2Parameters(memorySize, iterations, degreeOfParallelism, salt, hash);
        return true;
    }

    /// <summary>Lee un entero de un campo con prefijo (p. ej. <c>m=19456</c>).</summary>
    private static bool TryReadInt(string field, string prefix, out int value)
    {
        value = 0;
        return field.StartsWith(prefix, StringComparison.Ordinal)
            && int.TryParse(
                field.AsSpan(prefix.Length),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out value);
    }

    /// <summary>Codifica en Base64 sin relleno, como exige el formato PHC.</summary>
    private static string ToB64(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=');

    /// <summary>Decodifica Base64 sin relleno, restituyendo los caracteres '=' omitidos.</summary>
    private static bool TryFromB64(string value, out byte[] bytes)
    {
        bytes = [];

        var padded = value.PadRight((value.Length + 3) / 4 * 4, '=');
        var buffer = new byte[padded.Length / 4 * 3];
        if (!Convert.TryFromBase64String(padded, buffer, out var written) || written == 0)
        {
            return false;
        }

        bytes = buffer[..written];
        return true;
    }

    /// <summary>Parámetros extraídos de una cadena PHC.</summary>
    private readonly record struct Argon2Parameters(
        int MemorySize,
        int Iterations,
        int DegreeOfParallelism,
        byte[] Salt,
        byte[] Hash);
}
