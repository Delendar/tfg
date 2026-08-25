namespace Tfg.Domain.Layouts;

/// <summary>
/// Voto de un usuario a una vinculación plano-POI. Se corresponde con la tabla
/// <c>upvotes</c>.
/// </summary>
/// <remarks>
/// RN-70.2: el voto se elimina con la cuenta y no se anonimiza, porque es una
/// opinión atribuida a una persona. Sin autor no se podría garantizar que una
/// vinculación no acumule votos de la misma cuenta.
/// </remarks>
public class Upvote
{
    /// <summary>Usuario que emite el voto.</summary>
    public int UserId { get; set; }

    /// <summary>Vinculación plano-POI votada.</summary>
    public int PoiLayoutId { get; set; }

    /// <summary>Momento del voto.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
