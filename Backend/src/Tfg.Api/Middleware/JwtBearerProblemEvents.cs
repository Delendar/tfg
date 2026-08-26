using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Tfg.Api.Middleware;

/// <summary>
/// Hace que el 401 y el 403 del manejador de JWT Bearer salgan con el mismo cuerpo
/// <c>ProblemDetails</c> que el resto de errores de la API (EC-50.1).
/// </summary>
/// <remarks>
/// Sin esto, el reto de autenticación devuelve un 401 con el cuerpo vacío. El cliente
/// necesita la extensión <c>code</c> para distinguir «el token caducó, refresca» de «este
/// 401 es definitivo», que es la decisión que EC-40.7 confina a <c>lib/api-client.ts</c>.
/// </remarks>
public static class JwtBearerProblemEvents
{
    /// <summary>Construye los eventos que dan cuerpo a las respuestas de error.</summary>
    public static JwtBearerEvents Create() => new()
    {
        OnChallenge = async context =>
        {
            // Corta el reto por omisión, que escribiría un 401 sin cuerpo.
            context.HandleResponse();

            await WriteAsync(
                context.HttpContext,
                StatusCodes.Status401Unauthorized,
                "ERROR_UNAUTHENTICATED");
        },

        OnForbidden = context => WriteAsync(
            context.HttpContext,
            StatusCodes.Status403Forbidden,
            "ERROR_FORBIDDEN"),
    };

    /// <summary>Escribe el <c>ProblemDetails</c> por el servicio compartido.</summary>
    /// <param name="httpContext">Contexto de la petición en curso.</param>
    /// <param name="statusCode">Código de estado de la respuesta.</param>
    /// <param name="code">Código de error de EC-50.1 que va en la extensión <c>code</c>.</param>
    private static async Task WriteAsync(HttpContext httpContext, int statusCode, string code)
    {
        var problemDetailsService = httpContext.RequestServices
            .GetRequiredService<IProblemDetailsService>();

        httpContext.Response.StatusCode = statusCode;

        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = statusCode,
                Extensions = { ["code"] = code },
            },
        });
    }
}
