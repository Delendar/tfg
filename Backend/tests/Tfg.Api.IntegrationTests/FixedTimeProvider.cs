namespace Tfg.Api.IntegrationTests;

/// <summary>
/// Reloj detenido en un instante concreto (EC-40.8). Permite emitir un token ya caducado
/// sin dormir la prueba quince minutos.
/// </summary>
/// <param name="now">Instante que devolverá siempre <see cref="GetUtcNow"/>.</param>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => now;
}
