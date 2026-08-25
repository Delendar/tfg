namespace Tfg.Domain.Layouts;

/// <summary>
/// Vinculación entre un plano y el punto de venta que esquematiza. Se corresponde
/// con la tabla <c>poi_layouts</c>.
/// </summary>
/// <remarks>
/// RN-40.1: la vinculación la crea y la deshace solo el propietario del plano. Es
/// lo que se vota, y no el plano suelto: un mismo plano puede ser preciso para un
/// local y no para otro.
/// </remarks>
public class PoiLayout
{
    /// <summary>Identificador único autogenerado (<c>poi_layout_id</c>).</summary>
    public int PoiLayoutId { get; set; }

    /// <summary>Plano vinculado.</summary>
    public int LayoutId { get; set; }

    /// <summary>Punto de venta al que se vincula.</summary>
    public int PoiId { get; set; }

    /// <summary>
    /// RN-40.2: número de votos de esta vinculación. Contador desnormalizado que
    /// mantiene <c>Tfg.Application</c> en la misma transacción que el voto, nunca
    /// un <i>trigger</i>. Un CHECK impide que baje de cero.
    /// </summary>
    public int NumUpvotes { get; set; }

    /// <summary>Momento en que se creó la vinculación.</summary>
    public DateTimeOffset LinkedAt { get; set; }
}
