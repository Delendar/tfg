namespace Tfg.Domain.Catalog;

/// <summary>
/// Término del catálogo: lo que el usuario ve en el desplegable al añadir un
/// ítem a la lista, y a la vez el léxico con el que el emparejador reconoce los
/// nombres crudos de los sitios.
/// </summary>
/// <remarks>
/// Todo concepto tiene al menos un término «desnudo», con <see cref="Attributes"/>
/// vacío, para que el autocompletado consulte una sola tabla.
/// <para>
/// <see cref="Attributes"/> se reasigna entero, nunca se muta en el sitio: el
/// seguimiento de cambios de EF Core sobre un diccionario mapeado a <c>jsonb</c>
/// detecta la reasignación con seguridad y la mutación no.
/// </para>
/// </remarks>
public class CatalogTerm
{
    /// <summary>Identificador único autogenerado (<c>term_id</c>).</summary>
    public int TermId { get; set; }

    /// <summary>Concepto al que pertenece el término.</summary>
    public int ItemId { get; set; }

    /// <summary>Etiqueta visible, única en el catálogo: «Leche sin lactosa».</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Atributos que el término aporta sobre su concepto, por ejemplo
    /// <c>{"lactosa":"sin"}</c>. Las claves pertenecen al vocabulario de
    /// <see cref="ProductAttribute"/>. Vacío en el término desnudo.
    /// </summary>
    public Dictionary<string, string> Attributes { get; set; } = [];
}
