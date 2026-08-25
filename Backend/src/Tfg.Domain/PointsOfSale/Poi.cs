namespace Tfg.Domain.PointsOfSale;

/// <summary>
/// Punto de interés: el local físico al que se vincula un plano. Se corresponde
/// con la tabla <c>pois</c> descrita en <c>docs/arquitectura-de-datos.md</c>.
/// </summary>
/// <remarks>
/// No confundir con un <see cref="Site"/>: el sitio es la cadena y su catálogo en
/// la web, de donde salen los precios; el POI es una tienda concreta, identificada
/// preferentemente por su <c>Place ID</c> de Google Maps. <see cref="SiteId"/> es
/// el único punto que une los dos subsistemas.
/// Un POI es un hecho del mundo y no propiedad de nadie: lo puede dar de alta
/// cualquier usuario autenticado (RN-40.1).
/// </remarks>
public class Poi
{
    /// <summary>Identificador único autogenerado (<c>poi_id</c>).</summary>
    public int PoiId { get; set; }

    /// <summary>
    /// <c>Place ID</c> de la API de Google Maps, único en el sistema, o <c>null</c>
    /// si el local no está registrado en Maps. El UNIQUE impide que el mismo local
    /// entre dos veces y parta sus planos entre dos filas.
    /// </summary>
    public string? PlaceId { get; set; }

    /// <summary>Nombre del punto de venta, por ejemplo «Gadis Alfonso Molina».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Cadena con escaneo de precios a la que pertenece, o <c>null</c>.</summary>
    public int? SiteId { get; set; }

    /// <summary>Latitud, o <c>null</c>. Va siempre acompañada de la longitud.</summary>
    public double? Latitude { get; set; }

    /// <summary>Longitud, o <c>null</c>. Va siempre acompañada de la latitud.</summary>
    public double? Longitude { get; set; }

    /// <summary>Dirección completa. Obligatoria si no hay <see cref="PlaceId"/>.</summary>
    public string? FullAddress { get; set; }

    /// <summary>Nombre de la calle.</summary>
    public string? StreetName { get; set; }

    /// <summary>
    /// Número de portal. Es texto y no un número porque «s/n», «12-14» y «3 bis»
    /// son numeraciones reales y frecuentes.
    /// </summary>
    public string? StreetNumber { get; set; }

    /// <summary>Piso o puerta, si hiciera falta.</summary>
    public string? Apartment { get; set; }

    /// <summary>Ciudad o localidad.</summary>
    public string? CityLocality { get; set; }

    /// <summary>Provincia.</summary>
    public string? StateProvince { get; set; }

    /// <summary>
    /// Código postal. Es una cadena de cinco dígitos y no un número: los ceros a
    /// la izquierda son significativos (01001, 08001).
    /// </summary>
    public string? PostalCode { get; set; }
}
