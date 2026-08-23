namespace Tfg.Domain.PointsOfSale;

/// <summary>
/// Suscripción de un usuario a un punto de venta compatible. El escaneo de
/// precios solo busca en los sitios que el usuario tiene suscritos.
/// </summary>
public class UserSite
{
    /// <summary>Usuario suscrito.</summary>
    public int UserId { get; set; }

    /// <summary>Sitio al que se suscribe.</summary>
    public int SiteId { get; set; }
}
