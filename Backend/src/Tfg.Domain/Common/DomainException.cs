namespace Tfg.Domain.Common;

/// <summary>
/// Incumplimiento de una regla de negocio detectado en un manejador de caso de uso
/// (EC-50.5). Su <see cref="Code"/> es el que la regla define, y viaja intacto hasta
/// el cuerpo de la respuesta (EC-50.1).
/// </summary>
/// <remarks>
/// No lleva el código de estado HTTP: <c>Tfg.Domain</c> no conoce ASP.NET Core (EC-40.1).
/// Lleva la naturaleza del fallo en <see cref="Kind"/>, y quien la traduce es
/// <c>Tfg.Api.Middleware.AppExceptionHandler</c>.
/// </remarks>
/// <param name="kind">Naturaleza del fallo.</param>
/// <param name="code">Código de la regla incumplida, p. ej. <c>ERROR_LOGIN_FAILED</c>.</param>
public sealed class DomainException(DomainErrorKind kind, string code) : Exception(code)
{
    /// <summary>Naturaleza del fallo; determina el código de estado en la frontera.</summary>
    public DomainErrorKind Kind { get; } = kind;

    /// <summary>Código de la regla incumplida, tal como lo define su <c>RN-NN</c>.</summary>
    public string Code { get; } = code;
}
