namespace Tfg.Domain.Pricing;

/// <summary>
/// Punto del histórico de precios de una oferta. La tabla es <em>append-only</em>
/// y el camino de lectura no la toca nunca.
/// </summary>
/// <remarks>
/// Se inserta solo cuando el precio cambia respecto al anterior, de modo que el
/// histórico es una función escalonada y no una copia diaria del catálogo
/// entero. Que un producto siga estando lo registra
/// <see cref="SiteProduct.LastSeenAt"/>, no esta tabla.
/// </remarks>
public class Price
{
    /// <summary>Identificador único autogenerado (<c>price_id</c>).</summary>
    public int PriceId { get; set; }

    /// <summary>Oferta a la que pertenece el precio.</summary>
    public int SiteProductId { get; set; }

    /// <summary>Importe en euros. Se corresponde con la columna <c>price</c>.</summary>
    public decimal Amount { get; set; }

    /// <summary>Precio por unidad de medida (€/l, €/kg). Nulo si no se conoce.</summary>
    public decimal? PricePerUnit { get; set; }

    /// <summary>Instante de la pasada de scraping que observó este precio.</summary>
    public DateTimeOffset ScrapedAt { get; set; }
}
