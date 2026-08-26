namespace Tfg.Api.Controllers;

/// <summary>Identidad que el servidor lee del JWT presentado.</summary>
/// <param name="Sub">Identificador del usuario; claim <c>sub</c>.</param>
/// <param name="Sid">Identificador de la sesión; claim <c>sid</c> (RN-20.5, condición 5).</param>
public sealed record WhoAmIResponse(string? Sub, string? Sid);
