namespace Tfg.Domain.PointsOfSale;

/// <summary>
/// Punto de venta con catálogo en línea del que el sistema extrae precios.
/// </summary>
/// <remarks>
/// No confundir con un POI: el POI es una tienda física identificada por su
/// <c>Place ID</c> de Google Maps. Un sitio es la cadena y su catálogo en la web.
/// </remarks>
public class Site
{
    /// <summary>Identificador único autogenerado (<c>site_id</c>).</summary>
    public int SiteId { get; set; }

    /// <summary>Nombre del sitio web.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Marca comercial de la cadena.</summary>
    public string Brand { get; set; } = string.Empty;

    /// <summary>URL del catálogo sobre el que se hace el scraping. Única.</summary>
    public string CatalogUrl { get; set; } = string.Empty;
}
