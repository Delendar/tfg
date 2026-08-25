namespace Tfg.Domain.Layouts;

/// <summary>
/// Plano de distribución de un punto de venta. Se corresponde con la tabla
/// <c>layouts</c> descrita en <c>docs/arquitectura-de-datos.md</c>.
/// </summary>
/// <remarks>
/// RN-30.1: <see cref="OwnerId"/> admite <c>null</c> porque al borrarse una cuenta
/// el plano se anonimiza en vez de eliminarse: otros usuarios pueden tenerlo
/// importado en su biblioteca y lo perderían. Un plano con propietario nulo no lo
/// puede modificar, vincular ni publicar nadie, sin tocar ninguna consulta: toda
/// comprobación de propiedad compara con <c>owner_id</c> y en SQL nada es igual a
/// <c>NULL</c>.
/// POCO sin dependencias de EF Core: la correspondencia con la tabla se define en
/// <c>Tfg.Infrastructure/Persistence/Configurations/LayoutConfiguration.cs</c>.
/// </remarks>
public class Layout
{
    /// <summary>Identificador único autogenerado (<c>layout_id</c>).</summary>
    public int LayoutId { get; set; }

    /// <summary>Propietario del plano, o <c>null</c> si la cuenta se ha borrado.</summary>
    public int? OwnerId { get; set; }

    /// <summary>
    /// Nombre visible del plano. Nace con valor por defecto porque el patrón
    /// «ID First» crea la fila antes de que el usuario haya escrito nada.
    /// </summary>
    public string Name { get; set; } = "Plano sin título";

    /// <summary>
    /// Descripción libre del autor, o <c>null</c>. RN-70.1 obliga a vaciarla al
    /// anonimizar la cuenta: es texto libre y puede contener datos personales.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// El plano en sí, como array JSON. Se guarda en la columna <c>layout</c>, de
    /// tipo JSONB; la propiedad no puede llamarse igual que su tipo contenedor.
    /// Su estructura está en <c>docs/diseño-tfg.md#planos-estructura</c> y su
    /// validación corresponde al editor, no a esta capa.
    /// </summary>
    public string LayoutJson { get; set; } = "[]";

    /// <summary>Número de columnas de la cuadrícula de Gridstack.</summary>
    public short GridCols { get; set; } = 12;

    /// <summary>Número de filas de la cuadrícula de Gridstack.</summary>
    public short GridRows { get; set; } = 12;

    /// <summary>Fecha de creación de la fila; es la que usa la purga de RN-30.3.</summary>
    public DateTimeOffset CreationDate { get; set; }

    /// <summary>Fecha de la última actualización del plano.</summary>
    public DateTimeOffset UpdateDate { get; set; }

    /// <summary>
    /// RN-30.2: <c>false</c> mientras el plano sea el borrador que crea el patrón
    /// «ID First»; el botón de guardar lo pone a <c>true</c>.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// RN-30.2: <c>true</c> cuando el plano es visible para terceros. Solo pasa a
    /// <c>true</c> si el plano tiene al menos un POI vinculado (RN-30.5).
    /// </summary>
    public bool IsPublished { get; set; }

    /// <summary>
    /// RN-30.4: plano del que se copió este, o <c>null</c> si no es una copia o si
    /// el original se ha eliminado.
    /// </summary>
    public int? ForkedFromLayoutId { get; set; }
}
