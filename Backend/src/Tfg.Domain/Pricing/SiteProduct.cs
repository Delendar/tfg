namespace Tfg.Domain.Pricing;

/// <summary>
/// Oferta concreta de un sitio: un producto de su catálogo en línea, con el
/// nombre crudo intacto y los atributos que el emparejador logró extraer.
/// </summary>
/// <remarks>
/// El dato crudo nunca se descarta. <see cref="RawName"/> se conserva tal cual
/// llegó porque es lo que permite reemparejar cuando el catálogo normalizado
/// cambia, y lo que se muestra al usuario en la comparativa.
/// <para>
/// No hay identidad de producto entre sitios: la misma leche en dos cadenas son
/// dos filas distintas sin nada que las una más allá del concepto.
/// </para>
/// </remarks>
public class SiteProduct
{
    /// <summary>Identificador único autogenerado (<c>site_product_id</c>).</summary>
    public int SiteProductId { get; set; }

    /// <summary>Sitio que vende esta oferta.</summary>
    public int SiteId { get; set; }

    /// <summary>Concepto del catálogo emparejado, o <c>null</c> mientras no lo haya.</summary>
    public int? ItemId { get; set; }

    /// <summary>Nombre literal del catálogo del sitio, sin normalizar.</summary>
    public string RawName { get; set; } = string.Empty;

    /// <summary>Marca del producto, si el sitio la publica por separado.</summary>
    public string? Brand { get; set; }

    /// <summary>
    /// Atributos extraídos de <see cref="RawName"/>, por ejemplo
    /// <c>{"grasa":"desnatada","lactosa":"sin"}</c>. Es la columna contra la que
    /// el escaneo aplica el filtro de atributos restrictivos.
    /// </summary>
    public Dictionary<string, string> Attributes { get; set; } = [];

    /// <summary>Contenido neto del envase, si se pudo extraer: 1, 500, 6.</summary>
    public decimal? NetContent { get; set; }

    /// <summary>
    /// Unidad del contenido: <c>l</c>, <c>ml</c>, <c>g</c>, <c>kg</c>, <c>ud</c>.
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>Código de barras, si el sitio lo publica. Hoy no se usa.</summary>
    public string? Gtin { get; set; }

    /// <summary>URL de la ficha del producto en el sitio.</summary>
    public string? Url { get; set; }

    /// <summary>Identificador del producto dentro del sitio, para reencontrar la fila.</summary>
    public string? ExternalId { get; set; }

    /// <summary>Estado del emparejamiento con el catálogo normalizado.</summary>
    public MatchStatus MatchStatus { get; set; }

    /// <summary>Última pasada de scraping en la que se vio esta oferta.</summary>
    public DateTimeOffset LastSeenAt { get; set; }

    /// <summary>
    /// Precio vigente, desnormalizado desde el histórico. Sin él, cada escaneo
    /// tendría que buscar el último precio de cada oferta, que es la parte cara
    /// de la consulta.
    /// </summary>
    public decimal? CurrentPrice { get; set; }

    /// <summary>
    /// Precio vigente por unidad de medida (€/l, €/kg). Nulo si no se conoce.
    /// </summary>
    public decimal? CurrentPricePerUnit { get; set; }
}
