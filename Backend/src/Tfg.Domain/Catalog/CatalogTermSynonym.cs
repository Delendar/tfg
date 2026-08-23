namespace Tfg.Domain.Catalog;

/// <summary>
/// Variante de escritura real de un término, tal como aparece en los catálogos
/// de los sitios: <c>s/lactosa</c>, <c>desnat.</c>, <c>0% m.g.</c>, plurales.
/// </summary>
/// <remarks>
/// Existe para que la suciedad de los catálogos ajenos no ensucie las etiquetas
/// que ve el usuario. Para el emparejador, un sinónimo es una etiqueta más de su
/// término.
/// </remarks>
public class CatalogTermSynonym
{
    /// <summary>La variante de escritura. Es la clave primaria.</summary>
    public string Synonym { get; set; } = string.Empty;

    /// <summary>Término del que es variante.</summary>
    public int TermId { get; set; }
}
