using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Tfg.Api.Controllers;

/// <summary>
/// Diagnóstico de la cadena de autenticación. No implementa ningún caso de uso: sirve
/// para comprobar de punta a punta que la emisión y la validación de tokens casan, en
/// las pruebas y en un despliegue.
/// </summary>
[ApiController]
[Route("api/diagnostics")]
public sealed class DiagnosticsController : ControllerBase
{
    /// <summary>Devuelve los claims de identidad del token presentado.</summary>
    /// <returns>El <c>sub</c> y el <c>sid</c> leídos del JWT (RN-20.5, condición 5).</returns>
    [HttpGet("whoami")]
    [Authorize]
    public IActionResult WhoAmI() =>
        Ok(new WhoAmIResponse(User.FindFirstValue("sub"), User.FindFirstValue("sid")));
}
