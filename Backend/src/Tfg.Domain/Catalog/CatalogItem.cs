namespace Tfg.Domain.Catalog;

/// <summary>
/// Concepto del catálogo normalizado: «Leche», «Yogur». Es el nivel al que se
/// calcula la co-ocurrencia del recomendador, y por eso se mantiene denso: en
/// torno a 150 filas para todo el sistema.
/// </summary>
/// <remarks>
/// POCO sin dependencias de EF Core: la correspondencia con la tabla se define
/// en <c>Tfg.Infrastructure/Persistence/Configurations/CatalogItemConfiguration.cs</c>.
/// </remarks>
public class CatalogItem
{
    /// <summary>Identificador único autogenerado (<c>item_id</c>).</summary>
    public int ItemId { get; set; }

    /// <summary>Nombre del concepto, único en el catálogo.</summary>
    public string Name { get; set; } = string.Empty;
}
