namespace Tfg.Domain.Layouts;

/// <summary>
/// Referencia de [Tu Biblioteca]: un plano que un usuario tiene guardado, propio
/// o importado de un tercero. Se corresponde con la tabla <c>user_layouts</c>.
/// </summary>
/// <remarks>
/// El propietario tiene siempre una fila aquí, insertada en la misma transacción
/// que el plano durante el patrón «ID First». Así la biblioteca es una única
/// consulta sobre esta tabla y no una unión con <c>layouts.owner_id</c>, que
/// dejaría de encontrar los planos propios en cuanto la cuenta se anonimizase.
/// </remarks>
public class UserLayout
{
    /// <summary>Usuario que tiene el plano guardado.</summary>
    public int UserId { get; set; }

    /// <summary>Plano guardado.</summary>
    public int LayoutId { get; set; }

    /// <summary>Momento en que se guardó; ordena la biblioteca.</summary>
    public DateTimeOffset SavedAt { get; set; }
}
