namespace Tfg.Domain.Catalog;

/// <summary>
/// Clave del vocabulario de atributos de producto y su carácter restrictivo.
/// </summary>
/// <remarks>
/// Un atributo restrictivo —<c>lactosa</c>, <c>gluten</c>— nunca se relaja en el
/// escaneo de precios: es un filtro duro, porque ofrecerle a un celíaco un
/// producto con gluten no es una recomendación imperfecta, es un error. Un
/// atributo relajable —<c>grasa</c>, <c>tratamiento</c>— sí se puede incumplir a
/// cambio de encontrar una oferta.
/// </remarks>
public class ProductAttribute
{
    /// <summary>La clave del atributo. Es la clave primaria: <c>lactosa</c>.</summary>
    public string AttributeKey { get; set; } = string.Empty;

    /// <summary>Si es <c>true</c>, el atributo nunca se relaja al buscar ofertas.</summary>
    public bool IsRestrictive { get; set; }
}
