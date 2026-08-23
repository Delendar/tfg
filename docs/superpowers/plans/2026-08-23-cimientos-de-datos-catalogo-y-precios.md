# Cimientos de datos del catálogo y los precios — Plan de implementación

> **Para agentes ejecutores:** SUB-SKILL OBLIGATORIA: usa
> `superpowers:subagent-driven-development` (recomendada) o
> `superpowers:executing-plans` para ejecutar este plan tarea a tarea. Los pasos
> usan sintaxis de casilla (`- [ ]`) para el seguimiento.

**Objetivo:** dejar el esquema de base de datos del catálogo normalizado y del escaneo de precios
creado, migrado, sembrado y demostrado funcionando con la consulta real de escaneo, sin escribir
todavía ninguna lógica de negocio.

**Arquitectura:** entidades POCO en `Tfg.Domain` sin ninguna dependencia de EF Core, y su
correspondencia con las tablas en configuraciones con API fluida en `Tfg.Infrastructure`. De ahí
sale, generada y no escrita a mano, una única migración. Un sembrador idempotente carga el
vocabulario de atributos y un catálogo inicial, y un script SQL de verificación ejecuta la consulta
de escaneo del diseño contra datos de prueba para demostrar que el esquema sostiene la
funcionalidad.

**Stack:** C# / .NET 9, EF Core 9 con `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.4,
`EFCore.NamingConventions` 9.0.0, PostgreSQL 18 con la extensión `pg_trgm`.

**Spec:** [`docs/superpowers/specs/2026-08-22-catalogo-y-escaneo-de-precios-design.md`](/docs/superpowers/specs/2026-08-22-catalogo-y-escaneo-de-precios-design.md)

**Alcance:** este es el **plan 1 de 4**. Cubre solo la capa de datos. No incluye el emparejador, ni
el escaneo como caso de uso, ni el scraping, ni el frontend. Ver «Los otros tres planes» al final.

## Restricciones globales

Se copian del proyecto y aplican a **todas** las tareas.

- **EC-10.1** La especificación manda sobre el código. Si el código y el diseño discrepan, se
  corrige el código o se cambia primero el diseño (EC-70.3).
- **EC-10.3** Identificadores en inglés, comentarios en español.
- **EC-20.12** C#: indentación de 4 espacios, `PascalCase`, comilla doble. PostgreSQL: `snake_case`,
  generado por `EFCore.NamingConventions`; **nunca** se escribe a mano un `HasColumnName` salvo
  cuando el nombre de la propiedad y el de la columna difieren de verdad.
- **EC-20.5** Los booleanos se prefijan con `is`, `has`, `should` o `can`.
- **EC-20.6** Un tipo público por fichero, con el mismo nombre.
- **EC-20.7** La línea no pasa de 100 columnas.
- **EC-20.10** `Nullable` estricto: ya activado en `Backend/Directory.Build.props`.
- **EC-30.1** `///` en español en todo miembro público de `Domain` y `Application`. Es obligatorio:
  `GenerateDocumentationFile` está activo y `TreatWarningsAsErrors` convierte CS1591 en error.
- **EC-30.4** El código que implementa una regla de negocio cita su `RN-NN`.
- **EC-40.1** `Tfg.Domain` no referencia EF Core. Si aparece un `using Microsoft.EntityFrameworkCore`
  en `Domain`, la arquitectura se ha roto.
- **EC-60.2** **Están prohibidos los tests de la configuración fluida de EF Core.** Ver «Cómo se
  verifica este plan».
- **EC-60.3** No se añaden tests por iniciativa propia.
- **EC-70.4** Mensajes de commit en español, citando el `CU` o la `RN` cuando aplique.
- **EC-80.3** Ninguna dependencia nueva. Este plan no instala ni un paquete: `pg_trgm` es una
  extensión de PostgreSQL, no un paquete de NuGet.
- Un `dotnet build tfgapp.sln` sin avisos es parte de terminar cada tarea, no un extra.
  `TreatWarningsAsErrors` está activo: un aviso es un error de compilación.
- **Todo `DateTimeOffset` que se guarde tiene que estar en UTC.** Npgsql mapea
  `DateTimeOffset` a `timestamptz` solo con desplazamiento cero; con cualquier otro lanza
  excepción al escribir. Es la razón de usar `DateTimeOffset.UtcNow` y nunca `Now`.

## Cómo se verifica este plan

**Este plan no lleva ni un solo test automático, y es deliberado.** EC-60.1 fija tres sitios donde
el test es obligatorio —reglas `RN` en `Domain`, invariantes del plano y parseo de formatos
externos— y EC-60.2 prohíbe expresamente los tests de la configuración fluida de EF Core. Aquí no
hay ninguna de las tres cosas: no hay reglas de negocio todavía, solo la forma de las tablas.

El ciclo de rojo-verde se sustituye por otro igual de observable, y esto es lo que hace de bucle
de realimentación en cada tarea:

| En vez de | Aquí se hace |
|---|---|
| Escribir el test que falla | Escribir la entidad y su configuración |
| Verlo fallar | `dotnet build tfgapp.sln` y leer el error |
| Implementar | Corregir hasta que compile limpio |
| Verlo pasar | `dotnet ef migrations script` y **leer el SQL generado** |
| Refactorizar | Aplicar a la base de datos real y comprobarlo con `psql` |

La tarea 7 cierra el plan ejecutando la consulta de escaneo real del diseño contra datos de prueba.
Ese es el test de verdad de este plan: un esquema que compila y migra puede seguir estando mal; uno
sobre el que la consulta que sostiene la funcionalidad devuelve el resultado esperado, no.

---

## Antes de empezar: dos correcciones al orden que tenías en mente

**«Escribir el código C# que crea las tablas» no existe en EF Core code-first.** Lo que se escribe
son dos cosas, en dos proyectos distintos y por dos motivos distintos:

1. La **entidad POCO** en `Tfg.Domain`, que es un objeto del dominio y no sabe que existe una base
   de datos (EC-40.1). Describe *qué es* un término del catálogo.
2. La **configuración con API fluida** en `Tfg.Infrastructure/Persistence/Configurations/`, que
   describe *cómo se guarda*: tipos, longitudes, índices, claves ajenas.

La migración no se escribe: **se genera** con `dotnet ef migrations add` y se **revisa**. El paso
más bajo, por tanto, no es uno sino dos, y la separación entre ambos es la regla de arquitectura
más importante del backend.

**Casi no hay repositorios.** El diseño descarta expresamente el `IRepository<T>` genérico:
`Application` habla con la base de datos a través de `IAppDbContext` y solo se crea un repositorio
específico donde haya una consulta compleja de verdad. En toda esta funcionalidad hay exactamente
una: la consulta del escaneo. O sea, una interfaz, no una capa — y llega en el plan 2, no en este.

**Una sola migración para las nueve tablas.** `docs/información_desarrollo.md` ya fija la práctica
del proyecto: «durante la fase de modelado no se genera una migración por tabla: se escriben todas
las entidades y configuraciones, se genera una vez, se revisa el SQL con `migrations script` y se
corrige con `migrations remove` mientras no esté aplicada». Por eso las tareas 2, 3 y 4 terminan en
un build limpio y no en una migración, y la tarea 5 genera una sola.

**`IAppDbContext` no se toca en este plan.** Añadirle `DbSet` que nadie consume aún violaría EC-10.2
(«ninguna abstracción sin dos usos reales») y EC-80.5 («entregar el mínimo que cumple el
requisito»). El sembrador usa `AppDbContext` directamente porque vive en `Infrastructure`. Los
`DbSet` se publican en la interfaz en el plan 2, cuando haya manejadores que los usen.

---

## Estructura de ficheros

| Fichero | Responsabilidad |
|---|---|
| `Backend/src/Tfg.Domain/Catalog/CatalogItem.cs` | El concepto: «Leche» |
| `Backend/src/Tfg.Domain/Catalog/CatalogTerm.cs` | El término: «Leche sin lactosa» + sus atributos |
| `Backend/src/Tfg.Domain/Catalog/CatalogTermSynonym.cs` | Variante de escritura de un término |
| `Backend/src/Tfg.Domain/Catalog/ProductAttribute.cs` | Vocabulario de atributos y su carácter restrictivo |
| `Backend/src/Tfg.Domain/PointsOfSale/Site.cs` | Punto de venta con catálogo en línea |
| `Backend/src/Tfg.Domain/PointsOfSale/UserSite.cs` | Suscripción de un usuario a un sitio |
| `Backend/src/Tfg.Domain/Pricing/SiteProduct.cs` | La oferta de un sitio, con el dato crudo intacto |
| `Backend/src/Tfg.Domain/Pricing/MatchStatus.cs` | Estado del emparejamiento: pendiente o emparejado |
| `Backend/src/Tfg.Domain/Pricing/Price.cs` | Punto del histórico de precios |
| `Backend/src/Tfg.Domain/ShoppingLists/ShoppingList.cs` | Lista de la compra |
| `Backend/src/Tfg.Domain/ShoppingLists/ShoppingListItem.cs` | Ítem de una lista |
| `Backend/src/Tfg.Infrastructure/Persistence/Configurations/*Configuration.cs` | Una por entidad: tipos, índices, claves ajenas |
| `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs` | `DbSet` y la extensión `pg_trgm` |
| `Backend/src/Tfg.Infrastructure/Persistence/CatalogSeeder.cs` | Carga idempotente del vocabulario y del catálogo inicial |
| `Backend/src/Tfg.Api/Program.cs` | Invoca el sembrador en Development |
| `Backend/scripts/verificacion-esquema.sql` | Demostración de la consulta de escaneo contra datos de prueba |

Cada entidad va en su fichero por EC-20.6, y cada configuración también: son ficheros pequeños que
se leen enteros de una vez, que es lo que hace fiable editarlos.

---

## Tarea 1: Formalizar el esquema en `arquitectura-de-datos.md`

**Por qué va primero:** EC-10.1 dice que la especificación manda sobre el código, y EC-10.4 obliga a
leer el documento de diseño antes de escribir. Hoy `arquitectura-de-datos.md` describe un modelo que
la especificación de diseño ya sustituyó. Si se escriben las entidades antes de arreglarlo, el
documento normativo del proyecto queda contradiciendo al código desde el primer commit, y la memoria
del TFG se escribe desde ese documento.

**Ficheros:**
- Modificar: `docs/arquitectura-de-datos.md`
- Modificar: `docs/file_structure.md`

**Interfaces:**
- Consume: nada.
- Produce: la definición normativa de las nueve tablas que las tareas 2 a 4 transcriben a C#.

- [ ] **Paso 1: Reescribir la sección «Sistema de recomendación por co-ocurrencia»**

Sustituir el apartado `### Normalización de productos` (hoy solo `catalog_items` con `item_id` y
`name`) por las cuatro tablas del catálogo tal como están en la sección «Modelo de datos» de la
especificación: `catalog_items`, `catalog_terms`, `catalog_term_synonyms` y `product_attributes`,
con sus columnas, tipos, restricciones e índices, y con el motivo de cada índice.

- [ ] **Paso 2: Reescribir la sección «Almacenamiento de precios»**

Sustituirla por `site_products` y `prices` de la especificación. Añadir `user_sites` bajo «Centros
compatibles». Dejar `sites` como está.

- [ ] **Paso 3: Actualizar `shopping_list_item`**

Clave subrogada `list_item_id`, `term_id` anulable con `ON DELETE RESTRICT`, `custom_name` anulable,
y el `CHECK` de que exactamente uno de los dos esté presente. `is_bought` ya está actualizado.

- [ ] **Paso 4: Eliminar la sección `#### Dudas`**

Queda respondida por el diseño: en `prices` se inserta, no se actualiza, y solo cuando el precio
cambia.

- [ ] **Paso 5: Añadir el directorio `Catalog/` a `file_structure.md`**

En el árbol de `Tfg.Domain`, entre `Users/` y `Layouts/`:

```text
│   │   ├── Catalog/                # CatalogItem, CatalogTerm, ProductAttribute (RN-50)
```

- [ ] **Paso 6: Comprobar que no queda ningún enlace roto**

```bash
grep -n "/Documentacion/" docs/arquitectura-de-datos.md
```

Esperado: sin resultados. `/Documentacion/` es la ruta antigua y ya no existe.

- [ ] **Paso 7: Commit**

```bash
git add docs/arquitectura-de-datos.md docs/file_structure.md
git commit -m "Arquitectura de datos del catálogo normalizado y de los precios"
```

---

## Tarea 2: Entidades y configuración del catálogo

**Ficheros:**
- Crear: `Backend/src/Tfg.Domain/Catalog/CatalogItem.cs`
- Crear: `Backend/src/Tfg.Domain/Catalog/CatalogTerm.cs`
- Crear: `Backend/src/Tfg.Domain/Catalog/CatalogTermSynonym.cs`
- Crear: `Backend/src/Tfg.Domain/Catalog/ProductAttribute.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/CatalogItemConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/CatalogTermConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/CatalogTermSynonymConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/ProductAttributeConfiguration.cs`
- Modificar: `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs`

**Interfaces:**
- Consume: la tarea 1.
- Produce: `CatalogItem { int ItemId; string Name }`,
  `CatalogTerm { int TermId; int ItemId; string Label; Dictionary<string, string> Attributes }`,
  `CatalogTermSynonym { string Synonym; int TermId }`,
  `ProductAttribute { string AttributeKey; bool IsRestrictive }`, y los `DbSet<T>`
  `CatalogItems`, `CatalogTerms`, `CatalogTermSynonyms`, `ProductAttributes` en `AppDbContext`.

- [ ] **Paso 1: Crear `CatalogItem`**

```csharp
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
```

- [ ] **Paso 2: Crear `CatalogTerm`**

```csharp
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
```

- [ ] **Paso 3: Crear `CatalogTermSynonym`**

```csharp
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
```

- [ ] **Paso 4: Crear `ProductAttribute`**

```csharp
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
```

- [ ] **Paso 5: Crear `CatalogItemConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="CatalogItem"/> con la tabla <c>catalog_items</c>.
/// </summary>
public class CatalogItemConfiguration : IEntityTypeConfiguration<CatalogItem>
{
    public void Configure(EntityTypeBuilder<CatalogItem> builder)
    {
        builder.ToTable("catalog_items");

        builder.HasKey(i => i.ItemId);

        builder.Property(i => i.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(i => i.Name).IsUnique();
    }
}
```

- [ ] **Paso 6: Crear `CatalogTermConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="CatalogTerm"/> con la tabla <c>catalog_terms</c>.
/// </summary>
public class CatalogTermConfiguration : IEntityTypeConfiguration<CatalogTerm>
{
    public void Configure(EntityTypeBuilder<CatalogTerm> builder)
    {
        builder.ToTable("catalog_terms");

        builder.HasKey(t => t.TermId);

        builder.Property(t => t.Label)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(t => t.Attributes)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.HasOne<CatalogItem>()
            .WithMany()
            .HasForeignKey(t => t.ItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => t.ItemId);
        builder.HasIndex(t => t.Label).IsUnique();

        // Autocompletado tolerante a erratas. Es un índice preventivo: con unos
        // cientos de filas el planificador no lo elegirá, pero es la única
        // consulta en camino interactivo y la tabla que más puede crecer.
        //
        // La sobrecarga con nombre es obligatoria aquí: HasIndex(x => x.Label)
        // sin nombre devolvería el índice único de la línea de arriba y lo
        // convertiría en GIN, en vez de crear un segundo índice.
        builder.HasIndex(t => t.Label, "ix_catalog_terms_label_trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops");
    }
}
```

- [ ] **Paso 7: Crear `CatalogTermSynonymConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="CatalogTermSynonym"/> con la tabla
/// <c>catalog_term_synonyms</c>.
/// </summary>
public class CatalogTermSynonymConfiguration : IEntityTypeConfiguration<CatalogTermSynonym>
{
    public void Configure(EntityTypeBuilder<CatalogTermSynonym> builder)
    {
        builder.ToTable("catalog_term_synonyms");

        builder.HasKey(s => s.Synonym);

        builder.Property(s => s.Synonym)
            .HasMaxLength(120);

        builder.HasOne<CatalogTerm>()
            .WithMany()
            .HasForeignKey(s => s.TermId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.TermId);
    }
}
```

- [ ] **Paso 8: Crear `ProductAttributeConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="ProductAttribute"/> con la tabla
/// <c>product_attributes</c>.
/// </summary>
public class ProductAttributeConfiguration : IEntityTypeConfiguration<ProductAttribute>
{
    public void Configure(EntityTypeBuilder<ProductAttribute> builder)
    {
        builder.ToTable("product_attributes");

        builder.HasKey(a => a.AttributeKey);

        builder.Property(a => a.AttributeKey)
            .HasMaxLength(30);

        builder.Property(a => a.IsRestrictive)
            .IsRequired()
            .HasDefaultValue(false);
    }
}
```

- [ ] **Paso 9: Declarar la extensión y los `DbSet` en `AppDbContext`**

En `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs`, añadir el `using` de
`Tfg.Domain.Catalog`, los cuatro `DbSet` bajo el de `Users`, y la extensión al principio de
`OnModelCreating`:

```csharp
    /// <summary>Tabla <c>catalog_items</c>: los conceptos del catálogo.</summary>
    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();

    /// <summary>Tabla <c>catalog_terms</c>: los términos que ve el usuario.</summary>
    public DbSet<CatalogTerm> CatalogTerms => Set<CatalogTerm>();

    /// <summary>Tabla <c>catalog_term_synonyms</c>: variantes de escritura.</summary>
    public DbSet<CatalogTermSynonym> CatalogTermSynonyms => Set<CatalogTermSynonym>();

    /// <summary>Tabla <c>product_attributes</c>: el vocabulario de atributos.</summary>
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Necesaria para el índice gin_trgm_ops del autocompletado. Sin esta
        // línea la migración no emite el CREATE EXTENSION y el CREATE INDEX
        // falla al aplicarse.
        modelBuilder.HasPostgresExtension("pg_trgm");

        // Aplica todas las configuraciones de Persistence/Configurations/.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
```

- [ ] **Paso 10: Compilar**

```bash
dotnet build tfgapp.sln
```

Esperado: `Build succeeded` sin avisos. Si aparece CS1591, falta un `///` en un miembro público de
`Domain` (EC-30.1).

- [ ] **Paso 11: Commit**

```bash
git add Backend/src/Tfg.Domain/Catalog Backend/src/Tfg.Infrastructure/Persistence
git commit -m "Entidades y configuración del catálogo normalizado"
```

---

## Tarea 3: Entidades y configuración de puntos de venta, ofertas y precios

**Ficheros:**
- Crear: `Backend/src/Tfg.Domain/PointsOfSale/Site.cs`
- Crear: `Backend/src/Tfg.Domain/PointsOfSale/UserSite.cs`
- Crear: `Backend/src/Tfg.Domain/Pricing/MatchStatus.cs`
- Crear: `Backend/src/Tfg.Domain/Pricing/SiteProduct.cs`
- Crear: `Backend/src/Tfg.Domain/Pricing/Price.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/SiteConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/UserSiteConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/SiteProductConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/PriceConfiguration.cs`
- Modificar: `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs`

**Interfaces:**
- Consume: `CatalogItem` de la tarea 2, `User` ya existente.
- Produce: `Site { int SiteId; string Name; string Brand; string CatalogUrl }`,
  `UserSite { int UserId; int SiteId }`, `MatchStatus { Pending = 0, Matched = 1 }`,
  `SiteProduct` con `SiteProductId`, `SiteId`, `ItemId` (`int?`), `RawName`, `Brand` (`string?`),
  `Attributes`, `NetContent` (`decimal?`), `Unit` (`string?`), `Gtin` (`string?`), `Url`
  (`string?`), `ExternalId` (`string?`), `MatchStatus`, `LastSeenAt`, `CurrentPrice` (`decimal?`),
  `CurrentPricePerUnit` (`decimal?`); `Price { int PriceId; int SiteProductId; decimal Amount;
  decimal? PricePerUnit; DateTimeOffset ScrapedAt }`.

- [ ] **Paso 1: Crear `Site`**

```csharp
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
```

- [ ] **Paso 2: Crear `UserSite`**

```csharp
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
```

- [ ] **Paso 3: Crear `MatchStatus`**

```csharp
namespace Tfg.Domain.Pricing;

/// <summary>
/// Estado del emparejamiento de una oferta con el catálogo normalizado.
/// </summary>
public enum MatchStatus : short
{
    /// <summary>Sin emparejar. El escaneo de precios la ignora.</summary>
    Pending = 0,

    /// <summary>Emparejada con un concepto del catálogo.</summary>
    Matched = 1,
}
```

- [ ] **Paso 4: Crear `SiteProduct`**

```csharp
namespace Tfg.Domain.Pricing;

/// <summary>
/// Oferta concreta de un sitio: un producto de su catálogo en línea, con el
/// nombre crudo intacto y los atributos que el emparejador logró extraer.
/// </summary>
/// <remarks>
/// El dato crudo nunca se descarta. <see cref="RawName"/> se conserva tal cual
/// llegó porque es lo que permite reemparejar cuando el catálogo normalizado
/// cambia, y lo que se muestra al usuario en la comparativa.
/// <para>
/// No hay identidad de producto entre sitios: la misma leche en dos cadenas son
/// dos filas distintas sin nada que las una más allá del concepto.
/// </para>
/// </remarks>
public class SiteProduct
{
    /// <summary>Identificador único autogenerado (<c>site_product_id</c>).</summary>
    public int SiteProductId { get; set; }

    /// <summary>Sitio que vende esta oferta.</summary>
    public int SiteId { get; set; }

    /// <summary>Concepto del catálogo emparejado, o <c>null</c> mientras no lo haya.</summary>
    public int? ItemId { get; set; }

    /// <summary>Nombre literal del catálogo del sitio, sin normalizar.</summary>
    public string RawName { get; set; } = string.Empty;

    /// <summary>Marca del producto, si el sitio la publica por separado.</summary>
    public string? Brand { get; set; }

    /// <summary>
    /// Atributos extraídos de <see cref="RawName"/>, por ejemplo
    /// <c>{"grasa":"desnatada","lactosa":"sin"}</c>. Es la columna contra la que
    /// el escaneo aplica el filtro de atributos restrictivos.
    /// </summary>
    public Dictionary<string, string> Attributes { get; set; } = [];

    /// <summary>Contenido neto del envase, si se pudo extraer: 1, 500, 6.</summary>
    public decimal? NetContent { get; set; }

    /// <summary>Unidad del contenido: <c>l</c>, <c>ml</c>, <c>g</c>, <c>kg</c>, <c>ud</c>.</summary>
    public string? Unit { get; set; }

    /// <summary>Código de barras, si el sitio lo publica. Hoy no se usa.</summary>
    public string? Gtin { get; set; }

    /// <summary>URL de la ficha del producto en el sitio.</summary>
    public string? Url { get; set; }

    /// <summary>Identificador del producto dentro del sitio, para reencontrar la fila.</summary>
    public string? ExternalId { get; set; }

    /// <summary>Estado del emparejamiento con el catálogo normalizado.</summary>
    public MatchStatus MatchStatus { get; set; }

    /// <summary>Última pasada de scraping en la que se vio esta oferta.</summary>
    public DateTimeOffset LastSeenAt { get; set; }

    /// <summary>
    /// Precio vigente, desnormalizado desde el histórico. Sin él, cada escaneo
    /// tendría que buscar el último precio de cada oferta, que es la parte cara
    /// de la consulta.
    /// </summary>
    public decimal? CurrentPrice { get; set; }

    /// <summary>Precio vigente por unidad de medida (€/l, €/kg). Nulo si no se conoce.</summary>
    public decimal? CurrentPricePerUnit { get; set; }
}
```

- [ ] **Paso 5: Crear `Price`**

```csharp
namespace Tfg.Domain.Pricing;

/// <summary>
/// Punto del histórico de precios de una oferta. La tabla es <em>append-only</em>
/// y el camino de lectura no la toca nunca.
/// </summary>
/// <remarks>
/// Se inserta solo cuando el precio cambia respecto al anterior, de modo que el
/// histórico es una función escalonada y no una copia diaria del catálogo
/// entero. Que un producto siga estando lo registra
/// <see cref="SiteProduct.LastSeenAt"/>, no esta tabla.
/// </remarks>
public class Price
{
    /// <summary>Identificador único autogenerado (<c>price_id</c>).</summary>
    public int PriceId { get; set; }

    /// <summary>Oferta a la que pertenece el precio.</summary>
    public int SiteProductId { get; set; }

    /// <summary>Importe en euros. Se corresponde con la columna <c>price</c>.</summary>
    public decimal Amount { get; set; }

    /// <summary>Precio por unidad de medida (€/l, €/kg). Nulo si no se conoce.</summary>
    public decimal? PricePerUnit { get; set; }

    /// <summary>Instante de la pasada de scraping que observó este precio.</summary>
    public DateTimeOffset ScrapedAt { get; set; }
}
```

- [ ] **Paso 6: Crear `SiteConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.PointsOfSale;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Site"/> con la tabla <c>sites</c>.
/// </summary>
public class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> builder)
    {
        builder.ToTable("sites");

        builder.HasKey(s => s.SiteId);

        builder.Property(s => s.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.Brand)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.CatalogUrl)
            .HasMaxLength(500)
            .IsRequired();

        builder.HasIndex(s => s.CatalogUrl).IsUnique();
    }
}
```

- [ ] **Paso 7: Crear `UserSiteConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.PointsOfSale;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="UserSite"/> con la tabla <c>user_sites</c>.
/// </summary>
public class UserSiteConfiguration : IEntityTypeConfiguration<UserSite>
{
    public void Configure(EntityTypeBuilder<UserSite> builder)
    {
        builder.ToTable("user_sites");

        builder.HasKey(us => new { us.UserId, us.SiteId });

        // RN-70.2: la suscripción es dato personal sin uso estadístico, así que
        // se elimina con la cuenta.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(us => us.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Site>()
            .WithMany()
            .HasForeignKey(us => us.SiteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(us => us.SiteId);
    }
}
```

- [ ] **Paso 8: Crear `SiteProductConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;
using Tfg.Domain.PointsOfSale;
using Tfg.Domain.Pricing;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="SiteProduct"/> con la tabla <c>site_products</c>.
/// </summary>
public class SiteProductConfiguration : IEntityTypeConfiguration<SiteProduct>
{
    public void Configure(EntityTypeBuilder<SiteProduct> builder)
    {
        builder.ToTable("site_products");

        builder.HasKey(p => p.SiteProductId);

        builder.Property(p => p.RawName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.Brand).HasMaxLength(80);

        builder.Property(p => p.Attributes)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(p => p.NetContent).HasPrecision(8, 3);
        builder.Property(p => p.Unit).HasMaxLength(5);
        builder.Property(p => p.Gtin).HasMaxLength(14);
        builder.Property(p => p.Url).HasMaxLength(500);
        builder.Property(p => p.ExternalId).HasMaxLength(100);

        builder.Property(p => p.MatchStatus).IsRequired();
        builder.Property(p => p.LastSeenAt).IsRequired();

        builder.Property(p => p.CurrentPrice).HasPrecision(10, 2);
        builder.Property(p => p.CurrentPricePerUnit).HasPrecision(10, 4);

        builder.HasOne<Site>()
            .WithMany()
            .HasForeignKey(p => p.SiteId)
            .OnDelete(DeleteBehavior.Cascade);

        // El emparejamiento se deshace, no arrastra la oferta: el dato crudo se
        // conserva siempre.
        builder.HasOne<CatalogItem>()
            .WithMany()
            .HasForeignKey(p => p.ItemId)
            .OnDelete(DeleteBehavior.SetNull);

        // Reencuentra la fila en cada pasada de scraping sin duplicarla. Parcial
        // porque no todos los sitios publican un identificador de producto.
        builder.HasIndex(p => new { p.SiteId, p.ExternalId })
            .IsUnique()
            .HasFilter("external_id IS NOT NULL");

        // Por aquí entra el escaneo de precios. Sin nombre nuevo, esta llamada
        // reconfigura el índice que la convención ya crea para la clave ajena
        // de item_id en vez de añadir un segundo índice sobre la misma columna,
        // que es lo que se quiere: uno solo, y parcial.
        builder.HasIndex(p => p.ItemId)
            .HasDatabaseName("ix_site_products_item_id_matched")
            .HasFilter("match_status = 1");

        // Sostiene el filtro de atributos restrictivos (@>) del escaneo. Esta sí
        // es una tabla con volumen: aquí el GIN se amortiza.
        builder.HasIndex(p => p.Attributes).HasMethod("gin");
    }
}
```

- [ ] **Paso 9: Crear `PriceConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Pricing;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Price"/> con la tabla <c>prices</c>.
/// </summary>
public class PriceConfiguration : IEntityTypeConfiguration<Price>
{
    public void Configure(EntityTypeBuilder<Price> builder)
    {
        builder.ToTable("prices");

        builder.HasKey(p => p.PriceId);

        // La propiedad no puede llamarse Price porque la clase ya se llama así;
        // la columna sí, según el diseño de datos.
        builder.Property(p => p.Amount)
            .HasColumnName("price")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(p => p.PricePerUnit).HasPrecision(10, 4);

        builder.Property(p => p.ScrapedAt).IsRequired();

        builder.HasOne<SiteProduct>()
            .WithMany()
            .HasForeignKey(p => p.SiteProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.SiteProductId, p.ScrapedAt })
            .IsDescending(false, true);
    }
}
```

- [ ] **Paso 10: Añadir los `DbSet` a `AppDbContext`**

```csharp
    /// <summary>Tabla <c>sites</c>: puntos de venta con catálogo en línea.</summary>
    public DbSet<Site> Sites => Set<Site>();

    /// <summary>Tabla <c>user_sites</c>: suscripciones de usuario a sitios.</summary>
    public DbSet<UserSite> UserSites => Set<UserSite>();

    /// <summary>Tabla <c>site_products</c>: las ofertas de cada sitio.</summary>
    public DbSet<SiteProduct> SiteProducts => Set<SiteProduct>();

    /// <summary>Tabla <c>prices</c>: histórico append-only de precios.</summary>
    public DbSet<Price> Prices => Set<Price>();
```

- [ ] **Paso 11: Compilar**

```bash
dotnet build tfgapp.sln
```

Esperado: `Build succeeded` sin avisos.

- [ ] **Paso 12: Commit**

```bash
git add Backend/src/Tfg.Domain Backend/src/Tfg.Infrastructure
git commit -m "Entidades y configuración de puntos de venta, ofertas y precios"
```

---

## Tarea 4: Entidades y configuración de las listas de la compra

**Aviso de alcance:** la especificación de diseño describe `shopping_list_item` como «modificada»,
pero en el código **no existe ninguna de las dos tablas de listas**: hoy solo está `users`. Esta
tarea crea también `shopping_list`, que la especificación da por existente porque ya está en
`arquitectura-de-datos.md`. Sin ella, la clave ajena de `shopping_list_item` no tiene destino.

**Ficheros:**
- Crear: `Backend/src/Tfg.Domain/ShoppingLists/ShoppingList.cs`
- Crear: `Backend/src/Tfg.Domain/ShoppingLists/ShoppingListItem.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/ShoppingListConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/ShoppingListItemConfiguration.cs`
- Modificar: `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs`

**Interfaces:**
- Consume: `CatalogTerm` de la tarea 2, `User` ya existente.
- Produce: `ShoppingList { int ListId; int? UserId; bool IsActive; DateTimeOffset CreationDate;
  DateTimeOffset? DeactivationDate; short NumItems }`,
  `ShoppingListItem { int ListItemId; int ListId; int? TermId; string? CustomName; short Quantity;
  bool IsBought }`.

- [ ] **Paso 1: Crear `ShoppingList`**

```csharp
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
```

- [ ] **Paso 2: Crear `ShoppingListItem`**

```csharp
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
```

- [ ] **Paso 3: Crear `ShoppingListConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.ShoppingLists;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="ShoppingList"/> con la tabla <c>shopping_list</c>.
/// </summary>
public class ShoppingListConfiguration : IEntityTypeConfiguration<ShoppingList>
{
    public void Configure(EntityTypeBuilder<ShoppingList> builder)
    {
        builder.ToTable("shopping_list");

        builder.HasKey(l => l.ListId);

        builder.Property(l => l.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(l => l.CreationDate).IsRequired();

        builder.Property(l => l.NumItems)
            .IsRequired()
            .HasDefaultValue((short)0);

        // RN-70.2: al borrarse la cuenta la lista se anonimiza, no se elimina.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(l => l.UserId);
    }
}
```

- [ ] **Paso 4: Crear `ShoppingListItemConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Catalog;
using Tfg.Domain.ShoppingLists;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="ShoppingListItem"/> con la tabla
/// <c>shopping_list_item</c>.
/// </summary>
public class ShoppingListItemConfiguration : IEntityTypeConfiguration<ShoppingListItem>
{
    public void Configure(EntityTypeBuilder<ShoppingListItem> builder)
    {
        builder.ToTable("shopping_list_item", t => t.HasCheckConstraint(
            "ck_shopping_list_item_term_or_custom_name",
            "(term_id IS NULL) <> (custom_name IS NULL)"));

        builder.HasKey(i => i.ListItemId);

        builder.Property(i => i.CustomName).HasMaxLength(100);

        builder.Property(i => i.Quantity)
            .IsRequired()
            .HasDefaultValue((short)1);

        builder.Property(i => i.IsBought)
            .IsRequired()
            .HasDefaultValue(false);

        // RN-70.3: los ítems acompañan a la lista cuando esta se elimina
        // físicamente por no aportar nada al recomendador.
        builder.HasOne<ShoppingList>()
            .WithMany()
            .HasForeignKey(i => i.ListId)
            .OnDelete(DeleteBehavior.Cascade);

        // RESTRICT para que un retoque del sembrador no borre un término que
        // alguien tiene en su lista.
        builder.HasOne<CatalogTerm>()
            .WithMany()
            .HasForeignKey(i => i.TermId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => i.ListId);
    }
}
```

- [ ] **Paso 5: Añadir los `DbSet` a `AppDbContext`**

```csharp
    /// <summary>Tabla <c>shopping_list</c>: las listas de la compra.</summary>
    public DbSet<ShoppingList> ShoppingLists => Set<ShoppingList>();

    /// <summary>Tabla <c>shopping_list_item</c>: los ítems de cada lista.</summary>
    public DbSet<ShoppingListItem> ShoppingListItems => Set<ShoppingListItem>();
```

- [ ] **Paso 6: Compilar**

```bash
dotnet build tfgapp.sln
```

Esperado: `Build succeeded` sin avisos.

- [ ] **Paso 7: Commit**

```bash
git add Backend/src/Tfg.Domain Backend/src/Tfg.Infrastructure
git commit -m "Entidades y configuración de las listas de la compra"
```

---

## Tarea 5: Generar, revisar y aplicar la migración

**Por qué una sola migración:** es la práctica ya fijada en `docs/información_desarrollo.md`. Una
migración por tabla produciría nueve ficheros que solo tienen sentido juntos, y ninguno de ellos
sería revisable por separado.

**Ficheros:**
- Crear (generado): `Backend/src/Tfg.Infrastructure/Persistence/Migrations/<sello>_AddCatalogAndPricing.cs`
- Modificar (generado): `Backend/src/Tfg.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs`

**Interfaces:**
- Consume: todas las configuraciones de las tareas 2 a 4.
- Produce: las nueve tablas en la base de datos `tfg`.

- [ ] **Paso 1: Restaurar la herramienta de EF si hace falta**

```bash
dotnet tool restore
```

- [ ] **Paso 2: Generar la migración**

```bash
dotnet ef migrations add AddCatalogAndPricing -o Persistence/Migrations \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

Los tres parámetros son obligatorios:

- `-p` es donde viven las migraciones y `-s` de dónde se lee la configuración. Sin `-s` no se
  leen los *user-secrets* y falla con «Falta la cadena de conexión».
- `-o` es la ruta de salida. Sin él, `dotnet ef` genera en `Migrations/` y **el build falla**:
  `.editorconfig` exime de IDE0005 e IDE0161 solo a la ruta
  `Backend/src/Tfg.Infrastructure/Persistence/Migrations/*.cs`, y con `TreatWarningsAsErrors`
  un aviso de estilo es un error de compilación.

El nombre va en inglés y en `PascalCase` con el verbo delante, como cualquier otro identificador
(EC-10.3).

- [ ] **Paso 3: Revisar el SQL generado**

```bash
dotnet ef migrations script --idempotent -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

Comprobar en la salida, una por una:

| Qué buscar | Por qué |
|---|---|
| `CREATE EXTENSION IF NOT EXISTS pg_trgm` | Sin ella el índice trigrama falla al crearse |
| `attributes jsonb NOT NULL` en `catalog_terms` y en `site_products` | Si sale `hstore`, falta el `HasColumnType("jsonb")` |
| `USING gin (attributes)` en `site_products` | El índice del filtro `@>` del escaneo |
| `USING gin (label gin_trgm_ops)` en `catalog_terms` | El índice del autocompletado |
| `WHERE external_id IS NOT NULL` en el índice único | El índice parcial de reencuentro |
| `WHERE match_status = 1` en el índice de `item_id` | La entrada del escaneo |
| `CONSTRAINT ck_shopping_list_item_term_or_custom_name` | El `CHECK` de término o texto libre |
| `ON DELETE SET NULL` en `shopping_list.user_id` | RN-70.2, la anonimización |
| `ON DELETE RESTRICT` en `shopping_list_item.term_id` | Que el sembrador no borre términos en uso |
| Todos los identificadores en `snake_case` | `EFCore.NamingConventions` está haciendo su trabajo |

Si algo no cuadra, **corregir la configuración y regenerar**, no editar el fichero de migración:

```bash
dotnet ef migrations remove -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

`remove` solo funciona mientras la migración no esté aplicada.

- [ ] **Paso 4: Aplicar a la base de datos de desarrollo**

```bash
dotnet ef database update -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

Esperado: `Done.` sin errores.

Si falla con «permission denied to create extension "pg_trgm"», el rol `tfg_app` no es superusuario.
Se resuelve creando la extensión una sola vez con un rol que sí lo sea:

```bash
psql -U postgres -d tfg -c "CREATE EXTENSION IF NOT EXISTS pg_trgm;"
```

y repitiendo el `database update`.

- [ ] **Paso 5: Comprobar el resultado en la base de datos**

```bash
psql -h localhost -U tfg_app -d tfg -c "\dt"
psql -h localhost -U tfg_app -d tfg -c "\d site_products"
psql -h localhost -U tfg_app -d tfg -c "\d catalog_terms"
```

Esperado: diez tablas —las nueve nuevas más `users`—, los índices GIN listados en `\d`, y las
columnas `attributes` con tipo `jsonb`.

- [ ] **Paso 6: Commit**

```bash
git add Backend/src/Tfg.Infrastructure/Persistence/Migrations
git commit -m "Migración AddCatalogAndPricing: nueve tablas del catálogo y los precios"
```

---

## Tarea 6: Sembrador del vocabulario y del catálogo inicial

**Alcance deliberado:** este sembrador carga las cuatro filas de `product_attributes` —que son
definitivas— y un catálogo inicial pequeño, suficiente para verificar el esquema. **El catálogo
completo de unos 150 conceptos no se escribe aquí**, y no es un aplazamiento: la especificación dice
que la semilla se redacta a partir de un primer scrape real, y ese scrape no existe hasta el plan 3.
Escribir ahora 150 conceptos inventados sería escribir 150 conceptos que habría que tirar.

**Ficheros:**
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/CatalogSeeder.cs`
- Modificar: `Backend/src/Tfg.Api/Program.cs`

**Interfaces:**
- Consume: `AppDbContext` y las entidades de la tarea 2.
- Produce: `CatalogSeeder.SeedAsync(AppDbContext, CancellationToken)`, idempotente.

- [ ] **Paso 1: Crear `CatalogSeeder`**

```csharp
using Microsoft.EntityFrameworkCore;
using Tfg.Domain.Catalog;

namespace Tfg.Infrastructure.Persistence;

/// <summary>
/// Carga el vocabulario de atributos y el catálogo normalizado inicial.
/// </summary>
/// <remarks>
/// Es idempotente: inserta solo lo que falta, comparando por la clave natural
/// (el nombre del concepto, la etiqueta del término). Puede ejecutarse en cada
/// arranque sin duplicar nada.
/// <para>
/// El catálogo definitivo se redacta a partir de nombres crudos reales, no de
/// memoria. Este conjunto inicial es el mínimo para verificar el esquema.
/// </para>
/// </remarks>
public static class CatalogSeeder
{
    /// <summary>Vocabulario de atributos. <c>true</c> significa restrictivo.</summary>
    private static readonly (string Key, bool IsRestrictive)[] Attributes =
    [
        ("lactosa", true),
        ("gluten", true),
        ("grasa", false),
        ("tratamiento", false),
    ];

    /// <summary>
    /// Catálogo inicial: concepto, y por cada término su etiqueta, sus atributos
    /// y sus variantes de escritura.
    /// </summary>
    private static readonly (string Concept, (string Label,
        (string Key, string Value)[] Attributes, string[] Synonyms)[] Terms)[] Catalog =
    [
        ("Leche",
        [
            ("Leche", [], ["leches"]),
            ("Leche entera", [("grasa", "entera")], []),
            ("Leche semidesnatada", [("grasa", "semidesnatada")], ["semidesnat."]),
            ("Leche desnatada", [("grasa", "desnatada")], ["desnat.", "0% m.g."]),
            ("Leche sin lactosa", [("lactosa", "sin")], ["s/lactosa", "sin lactosa"]),
        ]),
        ("Yogur",
        [
            ("Yogur", [], ["yogures", "yoghurt"]),
            ("Yogur natural", [], []),
            ("Yogur sin lactosa", [("lactosa", "sin")], ["yogur s/lactosa"]),
        ]),
        ("Pan",
        [
            ("Pan", [], ["panes"]),
            ("Pan sin gluten", [("gluten", "sin")], ["pan s/gluten"]),
        ]),
        ("Zanahoria", [("Zanahoria", [], ["zanahorias"])]),
    ];

    /// <summary>
    /// Inserta lo que falte del vocabulario y del catálogo. No modifica ni borra
    /// nada de lo que ya exista.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var clavesExistentes = await db.ProductAttributes
            .Select(a => a.AttributeKey)
            .ToListAsync(cancellationToken);

        foreach (var (key, isRestrictive) in Attributes)
        {
            if (!clavesExistentes.Contains(key))
            {
                db.ProductAttributes.Add(
                    new ProductAttribute { AttributeKey = key, IsRestrictive = isRestrictive });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        foreach (var (concepto, terminos) in Catalog)
        {
            var item = await db.CatalogItems
                .FirstOrDefaultAsync(i => i.Name == concepto, cancellationToken);

            if (item is null)
            {
                item = new CatalogItem { Name = concepto };
                db.CatalogItems.Add(item);
                await db.SaveChangesAsync(cancellationToken);
            }

            foreach (var (label, atributos, sinonimos) in terminos)
            {
                var term = await db.CatalogTerms
                    .FirstOrDefaultAsync(t => t.Label == label, cancellationToken);

                if (term is null)
                {
                    term = new CatalogTerm
                    {
                        ItemId = item.ItemId,
                        Label = label,
                        Attributes = atributos.ToDictionary(a => a.Key, a => a.Value),
                    };
                    db.CatalogTerms.Add(term);
                    await db.SaveChangesAsync(cancellationToken);
                }

                foreach (var sinonimo in sinonimos)
                {
                    var existe = await db.CatalogTermSynonyms
                        .AnyAsync(s => s.Synonym == sinonimo, cancellationToken);

                    if (!existe)
                    {
                        db.CatalogTermSynonyms.Add(
                            new CatalogTermSynonym { Synonym = sinonimo, TermId = term.TermId });
                    }
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
```

**Nota sobre los sinónimos:** la clave primaria de `catalog_term_synonyms` es el propio texto, así
que un sinónimo no puede repetirse entre términos. Por eso «Yogur sin lactosa» usa
`yogur s/lactosa` y no `s/lactosa` a secas, que ya pertenece a «Leche sin lactosa». Si al ampliar
el catálogo hiciera falta el mismo sinónimo en dos términos, hay que cambiar la clave primaria en
el diseño antes de tocar el código (EC-70.3).

- [ ] **Paso 2: Invocar el sembrador en Development**

En `Backend/src/Tfg.Api/Program.cs`, añadir `using Tfg.Infrastructure.Persistence;` arriba y este
bloque justo después del `if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }` existente:

```csharp
if (app.Environment.IsDevelopment())
{
    // El catálogo normalizado es de solo lectura para el usuario: lo carga el
    // sistema. En despliegue se siembra como paso de puesta en marcha, no en
    // cada arranque.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await CatalogSeeder.SeedAsync(db, CancellationToken.None);
}
```

- [ ] **Paso 3: Compilar y arrancar la API**

```bash
dotnet build tfgapp.sln
dotnet run --project Backend/src/Tfg.Api
```

Esperado: arranca sin excepciones. Parar con Ctrl+C.

- [ ] **Paso 4: Comprobar la siembra**

```bash
psql -h localhost -U tfg_app -d tfg -c "SELECT * FROM product_attributes ORDER BY attribute_key;"
psql -h localhost -U tfg_app -d tfg -c "SELECT t.label, t.attributes FROM catalog_terms t JOIN catalog_items i ON i.item_id = t.item_id WHERE i.name = 'Leche' ORDER BY t.label;"
```

Esperado: cuatro atributos, con `lactosa` y `gluten` en `true`; cinco términos de «Leche», con
`{"grasa": "desnatada"}` en «Leche desnatada» y `{}` en «Leche».

- [ ] **Paso 5: Comprobar que es idempotente**

Arrancar la API una segunda vez y volver a contar:

```bash
psql -h localhost -U tfg_app -d tfg -c "SELECT count(*) FROM catalog_terms;"
```

Esperado: el mismo número que en el paso 4. Si crece, la comparación por clave natural está mal.

- [ ] **Paso 6: Commit**

```bash
git add Backend/src/Tfg.Infrastructure/Persistence/CatalogSeeder.cs Backend/src/Tfg.Api/Program.cs
git commit -m "Sembrador del vocabulario de atributos y del catálogo inicial"
```

---

## Tarea 7: Verificar el esquema con la consulta de escaneo real

**Esta es la tarea que justifica el plan.** Un esquema que compila y migra puede seguir siendo el
esquema equivocado. Lo que demuestra que estos cimientos son fiables es que la consulta que sostiene
la funcionalidad —la del escaneo de precios, con su filtro de atributos restrictivos y su
degradación gradual— devuelva exactamente lo que el diseño dice que debe devolver.

**Ficheros:**
- Crear: `Backend/scripts/verificacion-esquema.sql`

**Interfaces:**
- Consume: el esquema de la tarea 5 y el catálogo de la tarea 6.
- Produce: la demostración de que la consulta del plan 2 funciona sobre este esquema.

- [ ] **Paso 1: Escribir el script de verificación**

```sql
-- Verificación del esquema del catálogo y los precios.
-- Inserta datos de prueba, ejecuta la consulta del escaneo y deshace todo.
-- Uso: psql -h localhost -U tfg_app -d tfg -f Backend/scripts/verificacion-esquema.sql

BEGIN;

INSERT INTO sites (name, brand, catalog_url) VALUES
    ('Gadis en línea', 'Gadis',     'https://ejemplo.test/gadis'),
    ('Carrefour',      'Carrefour', 'https://ejemplo.test/carrefour');

INSERT INTO site_products
    (site_id, item_id, raw_name, brand, attributes, net_content, unit,
     match_status, last_seen_at, current_price, current_price_per_unit)
VALUES
    ((SELECT site_id FROM sites WHERE brand = 'Gadis'),
     (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
     'LECHE ENTERA GADIS BRIK 1L', 'Gadis',
     '{"grasa":"entera"}', 1, 'l', 1, now(), 0.89, 0.89),

    ((SELECT site_id FROM sites WHERE brand = 'Gadis'),
     (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
     'LECHE SIN LACTOSA GADIS BRIK 1L', 'Gadis',
     '{"lactosa":"sin"}', 1, 'l', 1, now(), 1.15, 1.15),

    ((SELECT site_id FROM sites WHERE brand = 'Gadis'),
     (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
     'LECHE DESNATADA SIN LACTOSA KAIKU BRIK 1L', 'Kaiku',
     '{"lactosa":"sin","grasa":"desnatada"}', 1, 'l', 1, now(), 1.29, 1.29),

    ((SELECT site_id FROM sites WHERE brand = 'Carrefour'),
     (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
     'LECHE SIN LACTOSA CARREFOUR PACK 6X1L', 'Carrefour',
     '{"lactosa":"sin"}', 6, 'l', 1, now(), 6.30, 1.05);

-- Los tres ítems de una lista imaginaria. En producción, el manejador pasa estas
-- tuplas ya partidas en restrictivos y relajables desde Tfg.Domain: la consulta
-- no consulta product_attributes.
WITH items_de_la_lista (list_item_id, item_id, restrictivos, relajables) AS (
    VALUES
        (1, (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
            '{"lactosa":"sin"}'::jsonb, '{}'::jsonb),
        (2, (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
            '{"lactosa":"sin"}'::jsonb, '{"grasa":"desnatada"}'::jsonb),
        (3, (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
            '{}'::jsonb, '{}'::jsonb)
)
SELECT DISTINCT ON (i.list_item_id, sp.site_id)
       i.list_item_id,
       s.brand,
       sp.raw_name,
       sp.current_price,
       sp.current_price_per_unit,
       (SELECT count(*) FROM jsonb_each_text(i.relajables) r
        WHERE sp.attributes ->> r.key = r.value) AS coincidencias
FROM   items_de_la_lista i
JOIN   site_products sp ON sp.item_id = i.item_id
JOIN   sites s          ON s.site_id  = sp.site_id
WHERE  sp.match_status  = 1
  AND  sp.last_seen_at  > now() - interval '7 days'
  AND  sp.attributes   @> i.restrictivos
  AND  sp.current_price IS NOT NULL
ORDER BY i.list_item_id, sp.site_id,
         coincidencias DESC,
         sp.current_price_per_unit ASC NULLS LAST,
         sp.current_price ASC;

ROLLBACK;
```

- [ ] **Paso 2: Ejecutarlo**

```bash
psql -h localhost -U tfg_app -d tfg -f Backend/scripts/verificacion-esquema.sql
```

- [ ] **Paso 3: Comprobar las seis filas esperadas**

| `list_item_id` | `brand` | `raw_name` | `current_price` | `coincidencias` |
|---|---|---|---|---|
| 1 | Carrefour | LECHE SIN LACTOSA CARREFOUR PACK 6X1L | 6.30 | 0 |
| 1 | Gadis | LECHE SIN LACTOSA GADIS BRIK 1L | 1.15 | 0 |
| 2 | Carrefour | LECHE SIN LACTOSA CARREFOUR PACK 6X1L | 6.30 | 0 |
| 2 | Gadis | LECHE DESNATADA SIN LACTOSA KAIKU BRIK 1L | 1.29 | 1 |
| 3 | Carrefour | LECHE SIN LACTOSA CARREFOUR PACK 6X1L | 6.30 | 0 |
| 3 | Gadis | LECHE ENTERA GADIS BRIK 1L | 0.89 | 0 |

Cada fila demuestra una decisión del diseño:

- **Ítem 1, Gadis** elige la de 1,15 € y no la de 1,29 €, y **descarta la leche entera de 0,89 €**
  aunque sea la más barata: no lleva `lactosa: sin` y el atributo es restrictivo. Es el filtro duro
  funcionando.
- **Ítem 2, Gadis** elige la de 1,29 €, **más cara** que la de 1,15 €, porque cumple la preferencia
  relajable `grasa: desnatada`. Es la degradación gradual funcionando: primero cuántas preferencias
  cumples, después el precio.
- **Carrefour** gana en precio por unidad con 1,05 €/l pese a costar 6,30 € el paquete. Es
  `current_price_per_unit` haciendo comparable un brik de 1 L con un pack de 6.
- **Ítem 3** no tiene restrictivos, así que entra la leche entera y gana por precio.

Si alguna fila no coincide, el esquema o los datos de prueba están mal: **no seguir al plan 2 hasta
que coincidan**.

- [ ] **Paso 4: Commit**

```bash
git add Backend/scripts/verificacion-esquema.sql
git commit -m "Verificación del esquema con la consulta del escaneo de precios"
```

---

## Qué queda demostrado al terminar

- Las nueve tablas existen en PostgreSQL con sus tipos, índices y restricciones.
- La extensión `pg_trgm` está instalada y el índice trigrama creado.
- Los `jsonb` son `jsonb` y no `hstore`.
- El `CHECK` de término o texto libre impide guardar un ítem inconsistente.
- El vocabulario de atributos está cargado y la siembra es idempotente.
- **La consulta que sostiene el escaneo de precios devuelve el resultado correcto**, incluidos el
  filtro restrictivo, la degradación gradual y la comparación por unidad de medida.

Nada de esto depende de que exista todavía ni un scraper ni un manejador. Ese es el objetivo: si el
esquema estuviera mal diseñado, se descubre aquí y no después de haber construido encima.

## Los otros tres planes

Este plan se detiene donde empieza la lógica. Los siguientes se escriben **cuando toque
ejecutarlos** y no ahora, porque cada uno depende de decisiones que se toman al ejecutar el
anterior; un plan detallado del frontend escrito hoy sería ficción sobre una API que aún no existe.

| Plan | Contenido | Depende de |
|---|---|---|
| **2. Dominio y escaneo** | RN-50 y RN-60 en `logica-de-negocio.md`, CU-07 a CU-12 en `especificacion-funcional.md`, el emparejador y el parseo de precios en `Domain` **con sus tests obligatorios** (EC-60.1), `IPriceScanRepository`, el manejador del escaneo y su controlador | Este plan |
| **3. Scraping** | Puerto `ISiteScraper`, un adaptador con AngleSharp por sitio, el `BackgroundService` con `PeriodicTimer`, y la redacción del catálogo completo a partir del primer scrape real | Planes 1 y 2 |
| **4. Frontend** | Autocompletado del catálogo, gestión de suscripciones a sitios y vista de comparativa de precios | Planes 1 a 3 |

El orden invierte una intuición razonable: **el escaneo se construye antes que el scraper**. Es
deliberado. El escaneo se puede verificar con filas insertadas a mano, como en la tarea 7, y es la
consulta que valida el diseño entero del esquema. Construir primero los scrapers significaría
descubrir un fallo de modelado después de haber escrito el código más frágil y más caro de mantener
del proyecto.
