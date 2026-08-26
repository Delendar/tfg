using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Diagnostics;
using Tfg.Domain.Common;

namespace Tfg.Api.Middleware;

/// <summary>
/// Traduce toda excepción no controlada al formato de error de EC-50.1.
/// </summary>
/// <remarks>
/// Lo activa el <c>app.UseExceptionHandler()</c> que ya estaba en <c>Program.cs</c>, que
/// hasta ahora no tenía a quién llamar. Escribe por <see cref="IProblemDetailsService"/>,
/// el mismo que usan los eventos de JWT Bearer, para que todos los errores de la API
/// tengan una sola forma vengan de donde vengan.
/// </remarks>
/// <param name="problemDetailsService">Escritor compartido del cuerpo de error.</param>
/// <param name="logger">Registro; EC-50.2 prohíbe tragarse una excepción en silencio.</param>
public sealed class AppExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    /// <inheritdoc />
    [SuppressMessage(
        "Performance",
        "CA1848",
        Justification = "Solo se ejecuta ante una excepción, no en una ruta caliente: la " +
            "plantilla de LoggerMessage no compensa aquí.")]
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, code) = Describe(exception);

        if (exception is DomainException)
        {
            // Tráfico normal: un login fallido no es una incidencia del servidor, y
            // registrarlo como error acaba haciendo que se ignore el log entero.
            logger.LogInformation("Regla de negocio incumplida: {Code}", code);
        }
        else
        {
            logger.LogError(exception, "Excepción no prevista; se responde {Code}", code);
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = statusCode,
                Extensions = { ["code"] = code },
            },
        });
    }

    /// <summary>
    /// Código de estado y código de error de EC-50.1 que corresponden a la excepción.
    /// </summary>
    private static (int StatusCode, string Code) Describe(Exception exception)
    {
        if (exception is not DomainException domainException)
        {
            // Nada del mensaje ni de la traza de una excepción imprevista sale al cliente.
            return (StatusCodes.Status500InternalServerError, "ERROR_INTERNAL");
        }

        var statusCode = domainException.Kind switch
        {
            DomainErrorKind.Validation => StatusCodes.Status400BadRequest,
            DomainErrorKind.Unauthenticated => StatusCodes.Status401Unauthorized,
            DomainErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            DomainErrorKind.NotFound => StatusCodes.Status404NotFound,
            DomainErrorKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        };

        return (statusCode, domainException.Code);
    }
}
