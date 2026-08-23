namespace Tfg.Domain.ShoppingLists;

/// <summary>
/// Ítem de una lista de la compra: o un término del catálogo, o texto libre.
/// </summary>
/// <remarks>
/// La clave es subrogada y no <c>(list_id, item_id)</c>: un usuario querrá poner
/// «leche sin lactosa» y «leche entera» en la misma lista, y son el mismo
/// concepto.
/// <para>
/// Exactamente uno de <see cref="TermId"/> y <see cref="CustomName"/> está
/// presente, y lo impone un <c>CHECK</c> en la base de datos. El texto libre es
/// la vía de escape para lo que el catálogo no cubre: se guarda y se muestra,
/// pero no se escanea ni alimenta al recomendador.
/// </para>
/// </remarks>
public class ShoppingListItem
{
    /// <summary>Identificador único autogenerado (<c>list_item_id</c>).</summary>
    public int ListItemId { get; set; }

    /// <summary>Lista a la que pertenece el ítem.</summary>
    public int ListId { get; set; }

    /// <summary>Término del catálogo elegido en el autocompletado, o <c>null</c>.</summary>
    public int? TermId { get; set; }

    /// <summary>Texto libre escrito por el usuario, o <c>null</c>.</summary>
    public string? CustomName { get; set; }

    /// <summary>Cantidad del ítem.</summary>
    public short Quantity { get; set; } = 1;

    /// <summary>
    /// <c>true</c> cuando el usuario ha marcado la casilla del ítem como
    /// comprado. Es el atributo que alimenta al recomendador: la co-ocurrencia
    /// se calcula sobre lo comprado junto, no sobre lo listado junto.
    /// </summary>
    public bool IsBought { get; set; }
}
