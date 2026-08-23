namespace Tfg.Domain.ShoppingLists;

/// <summary>
/// Lista de la compra de un usuario.
/// </summary>
/// <remarks>
/// RN-70.2: <see cref="UserId"/> admite <c>null</c> porque al borrarse una cuenta
/// la lista se anonimiza en vez de eliminarse, para no perder el corpus del
/// recomendador por co-ocurrencia. Una lista con autor nulo deja de ser
/// accesible sin tocar ninguna consulta: toda consulta de usuario filtra por
/// <c>user_id</c> y en SQL nada es igual a <c>NULL</c>.
/// </remarks>
public class ShoppingList
{
    /// <summary>Identificador único autogenerado (<c>list_id</c>).</summary>
    public int ListId { get; set; }

    /// <summary>Autor de la lista, o <c>null</c> si la cuenta se ha borrado.</summary>
    public int? UserId { get; set; }

    /// <summary>
    /// <c>false</c> cuando el usuario la ha borrado desde la interfaz y la lista
    /// se conserva solo como material del recomendador (RN-70.3).
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Fecha de creación de la lista.</summary>
    public DateTimeOffset CreationDate { get; set; }

    /// <summary>Fecha en la que dejó de estar activa, o <c>null</c> si sigue activa.</summary>
    public DateTimeOffset? DeactivationDate { get; set; }

    /// <summary>Número de ítems, para aplicar el límite por lista.</summary>
    public short NumItems { get; set; }
}
