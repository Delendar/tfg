# Modelado de datos de planos, POIs, biblioteca y valoraciones — Plan de implementación

> **Para agentes ejecutores:** SUB-SKILL OBLIGATORIA: usa
> `superpowers:subagent-driven-development` (recomendada) o
> `superpowers:executing-plans` para ejecutar este plan tarea a tarea. Los pasos
> usan sintaxis de casilla (`- [ ]`) para el seguimiento.

**Objetivo:** dejar escritas en los documentos normativos y creadas en PostgreSQL las cinco tablas
del subsistema de planos —`layouts`, `user_layouts`, `pois`, `poi_layouts` y `upvotes`—, con las
nueve reglas de negocio nuevas y los once casos de uso numerados que las invocan, verificadas con las
consultas y los borrados reales que la lógica de negocio va a ejecutar, sin escribir todavía ni un
manejador ni un controlador.

**Arquitectura:** las cinco tablas se especifican primero en `arquitectura-de-datos.md`,
`logica-de-negocio.md`, `especificacion-funcional.md` y `diseño-tfg.md`, porque EC-10.1 dice que la
especificación manda sobre el código; solo después se transcriben a entidades POCO en `Tfg.Domain` y
a configuraciones con API fluida en `Tfg.Infrastructure`, de donde sale una única migración
generada. El cierre del plan es un script SQL que ejecuta contra datos de prueba los UNIQUE, los
CHECK, los dos borrados en cascada y el plan de ejecución del índice de valoración.

**Stack:** C# / .NET 9, EF Core 9 con `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.4,
`EFCore.NamingConventions` 9.0.0, PostgreSQL 18.

**Spec:** [`docs/superpowers/specs/2026-08-25-planos-pois-y-valoraciones-design.md`](/docs/superpowers/specs/2026-08-25-planos-pois-y-valoraciones-design.md)

## Alcance: este plan es la etapa 1 de dos

Igual que el plan de sesiones, este separa el modelado de datos del desarrollo de las
funcionalidades.

| | Etapa 1 — **este plan** | Etapa 2 — plan aparte |
|---|---|---|
| **Qué** | Documentos normativos + esquema en PostgreSQL | El subsistema de planos funcionando de punta a punta |
| **Entrega** | Cinco tablas migradas y verificadas con las consultas reales | Editor, biblioteca, vinculación, publicación y voto |
| **Toca** | `docs/`, `Tfg.Domain`, `Tfg.Infrastructure`, `Backend/scripts/` | `Tfg.Application`, `Tfg.Api`, `tfgweb/` |
| **Tests** | Ninguno, y es deliberado (ver más abajo) | Los obligatorios de EC-60.1 para RN-30, RN-40 y para los invariantes del JSON del plano |

**La validación del contenido del JSONB no está en este plan, y no es un olvido.** Las diez
características de [`diseño-tfg.md#planos-validacion`](/docs/dise%C3%B1o-tfg.md#planos-validacion)
—conectividad de pasillos, adyacencia de las zonas de producto, solapamiento— son invariantes del
objeto de dominio `Layout` y del editor, no del modelado de datos. Merecen su propia especificación
cuando se aborde el editor, y entonces sí les aplicará EC-60.1, que las declara de test obligatorio.
Aquí la columna es `NOT NULL DEFAULT '[]'` y nada más.

**Tampoco entran** los manejadores y los controladores, la conversión del plano a grafo para el
cálculo de rutas, la normalización de direcciones con servicios externos, ni la moderación de planos
publicados. La especificación lo justifica en «Lo que este diseño deliberadamente no cubre».

## Restricciones globales

Se copian del proyecto y aplican a **todas** las tareas.

- **EC-10.1** La especificación manda sobre el código. Por eso las tareas 1 a 4 van antes que la 5.
- **EC-10.3** Identificadores en inglés, comentarios en español. El idioma del proyecto es el
  español: documentación, mensajes de commit y comentarios.
- **EC-20.5** Los booleanos se prefijan con `is`, `has`, `should` o `can`.
- **EC-20.6** Un tipo público por fichero, con el mismo nombre.
- **EC-20.7** La línea no pasa de 100 columnas.
- **EC-20.9** El vocabulario del dominio es obligatorio y no admite sinónimos: **plano** (no
  «layout» en prosa española), **POI** / punto de venta, **[Tu Biblioteca]**, **vincular**,
  **sitio** (`sites`) para la cadena con catálogo en línea, que **no** es un POI.
- **EC-20.10** `Nullable` estricto: ya activado en `Backend/Directory.Build.props`.
- **EC-20.12** C#: 4 espacios, `PascalCase`, comilla doble. PostgreSQL: `snake_case`, generado por
  `EFCore.NamingConventions`; **nunca** se escribe a mano un `HasColumnName` salvo cuando el nombre
  de la propiedad y el de la columna difieren de verdad. En este plan difieren **una sola vez**, en
  `Layout.LayoutJson` → `layout`, y el porqué está en la tarea 5.
- **EC-30.1** `///` en español en todo miembro público de `Domain` y `Application`. Es obligatorio:
  `GenerateDocumentationFile` está activo y `TreatWarningsAsErrors` convierte CS1591 en error.
- **EC-30.4** El código que implementa una regla de negocio cita su `RN-NN`.
- **EC-40.1** `Tfg.Domain` no referencia EF Core. Si aparece en `Domain` un `using` de
  `Microsoft.EntityFrameworkCore`, la arquitectura se ha roto.
- **EC-60.2** **Están prohibidos los tests de la configuración fluida de EF Core** y los del
  `ON DELETE CASCADE`, que es comportamiento de PostgreSQL y no código propio.
- **EC-60.3** No se añaden tests por iniciativa propia.
- **EC-70.4** Mensajes de commit en español, citando el `CU` o la `RN` cuando aplique. Los mensajes
  de commit de las tareas se dan abreviados con `-m`; si el agente que ejecuta el plan añade un
  *trailer* de coautoría, va como última línea del cuerpo y no dentro del asunto.
- **EC-80.3** Ninguna dependencia nueva. Este plan no instala ni un paquete. En particular **no se
  instala PostGIS**: la búsqueda por cercanía del mapa se resuelve con un filtro de caja sobre
  `latitude` y `longitude`.
- **EC-80.4** No se reformatea ni se refactoriza nada ajeno al cambio en curso. En
  `arquitectura-de-datos.md` se reescriben cinco secciones y **solo** esas cinco.
- **Convención de trazabilidad**: al añadir una regla, se añade el `CU` a su Trazabilidad; al tocar
  un caso de uso, se enlazan las `RN` que invoca. Los enlaces son rutas absolutas desde la raíz
  (`/docs/logica-de-negocio.md#...`). **Los enlaces ya escritos que apunten a `/Documentacion/` hay
  que corregirlos al tocarlos**: esa ruta ya no existe.
- Un `dotnet build tfgapp.sln` sin avisos es parte de terminar cada tarea de código, no un extra.
  `TreatWarningsAsErrors` está activo: un aviso es un error de compilación.
- **Todo `DateTimeOffset` que se guarde tiene que estar en UTC.** Npgsql mapea `DateTimeOffset` a
  `timestamptz` solo con desplazamiento cero; con cualquier otro lanza excepción al escribir. Es la
  razón de usar `DateTimeOffset.UtcNow` y nunca `Now`.

## Cómo se verifica este plan

**Este plan no lleva ni un solo test automático, igual que los dos anteriores de datos, y por el
mismo motivo.** EC-60.1 fija tres sitios donde el test es obligatorio —reglas `RN` implementadas en
`Domain`, invariantes del plano, y parseo de formatos externos— y aquí no hay ninguno de los tres:
las reglas RN-30.x y RN-40.x se **escriben** en esta etapa pero se **implementan** en la etapa 2, y
es allí donde llevan sus tests obligatorios; los invariantes del plano son la validación del JSONB,
que está fuera de alcance. Probar la configuración fluida de EF Core está expresamente prohibido por
EC-60.2.

El ciclo de rojo-verde se sustituye por otro igual de observable:

| En vez de | Aquí se hace |
|---|---|
| Escribir el test que falla | Escribir la entidad y su configuración |
| Verlo fallar | `dotnet build tfgapp.sln` y leer el error |
| Implementar | Corregir hasta que compile limpio |
| Verlo pasar | `dotnet ef migrations script` y **leer el SQL generado** |
| Refactorizar | Aplicar a la base de datos real y comprobarlo con `psql` |

La tarea 7 cierra el plan ejecutando contra datos de prueba los dos UNIQUE, los cinco CHECK, el
`SET NULL` del borrado de cuenta, los dos borrados en cascada y el plan de ejecución de la consulta
de valoración. Ese es el test de verdad de esta etapa: un esquema que compila y migra puede seguir
estando mal; uno sobre el que el duplicado se rechaza, el código postal conserva su cero inicial y
el borrado de un plano limpia sus votos, no.

## Cobertura de la especificación

Cada sección de la especificación de diseño, y dónde se cumple:

| Sección de la spec | Dónde |
|---|---|
| Modelo de datos: `layouts` | Tareas 1, 5 y 6 |
| Modelo de datos: `user_layouts` | Tareas 1, 5 y 6 |
| Modelo de datos: `pois` (renombrada) | Tareas 1, 5 y 6 |
| Modelo de datos: `poi_layouts` (renombrada) | Tareas 1, 5 y 6 |
| Modelo de datos: `upvotes` | Tareas 1, 5 y 6 |
| Los diecinueve defectos del diseño actual | Tarea 1 (los 1 a 16 y el 19 vía tarea 4), tarea 2 (el 18), tarea 3 (el 17) |
| Las *queries* no-CRUD de las cinco tablas | Tarea 1 (escritas), tarea 7 (ejecutadas) |
| Mantenimiento de `num_upvotes` | Tarea 2 (RN-40.2 y retoque de RN-70.2); su implementación, etapa 2 |
| RN-30.1 a RN-30.5 | Tarea 2 |
| RN-40.1 a RN-40.3 | Tarea 2 |
| RN-70.5 y el retoque en tres puntos de RN-70.2 | Tarea 2 |
| CU-07 a CU-17 | Tarea 3 |
| El `PENDIENTE` de `diseño-tfg.md` y la nota de la cuadrícula | Tarea 4 |
| Entidades, configuraciones y migración `AddLayouts` | Tareas 5 y 6 |
| `IAppDbContext` no se toca | Tarea 5, paso 11 |
| Script `verificacion-planos.sql`, las nueve comprobaciones de la spec | Tarea 7, en doce bloques |
| Validación del contenido del JSONB | **Etapa 2**, con su propia especificación |
| Manejadores, controladores, grafo de rutas, moderación | **Etapa 2** |

**Los cuatro últimos se aplazan a propósito, no se pierden.** Los `DbSet` no suben a
`IAppDbContext` porque no tienen ni un consumidor hasta que existan los manejadores; publicarlos
ahora sería una abstracción sin uso, que es lo que prohíbe EC-10.2 y lo que ya se decidió en los dos
planes de datos anteriores. Los tests van con el código que prueban.

## Estructura de ficheros

| Fichero | Responsabilidad |
|---|---|
| `Backend/src/Tfg.Domain/Layouts/Layout.cs` | El plano: JSON, metadatos, estado y procedencia |
| `Backend/src/Tfg.Domain/Layouts/UserLayout.cs` | La referencia de [Tu Biblioteca]: un usuario tiene un plano |
| `Backend/src/Tfg.Domain/Layouts/PoiLayout.cs` | La vinculación plano-POI y su contador de votos |
| `Backend/src/Tfg.Domain/Layouts/Upvote.cs` | El voto de un usuario a una vinculación |
| `Backend/src/Tfg.Domain/PointsOfSale/Poi.cs` | El local físico: `Place ID`, nombre, coordenadas y dirección |
| `.../Persistence/Configurations/LayoutConfiguration.cs` | `layouts`: dos CHECK, dos FK `SET NULL`, índice parcial |
| `.../Persistence/Configurations/UserLayoutConfiguration.cs` | `user_layouts`: PK compuesta, dos `CASCADE` |
| `.../Persistence/Configurations/PoiConfiguration.cs` | `pois`: UNIQUE de `place_id`, cuatro CHECK |
| `.../Persistence/Configurations/PoiLayoutConfiguration.cs` | `poi_layouts`: UNIQUE del par, CHECK del contador, índice de valoración |
| `.../Persistence/Configurations/UpvoteConfiguration.cs` | `upvotes`: PK compuesta, dos `CASCADE` |
| `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs` | Cinco `DbSet` nuevos |
| `Backend/src/Tfg.Infrastructure/Persistence/Migrations/*_AddLayouts.cs` | Generada, no escrita a mano |
| `Backend/scripts/verificacion-planos.sql` | Los doce bloques de comprobación contra datos de prueba |

`Poi.cs` va en `PointsOfSale/` y no en `Layouts/` porque un POI es un punto de venta y vive junto a
`Site` y `UserSite`, que son sus vecinos conceptuales; `PoiLayout` va en `Layouts/` porque lo que
modela es un atributo del plano —a qué locales corresponde—, no del local. `Layouts/` ya existe con
un `.gitkeep`: **no se borra al rellenarlo**.

---

## Tarea 1: El esquema en `arquitectura-de-datos.md`

**Ficheros:**

- Modificar: `docs/arquitectura-de-datos.md:131-249` (las cinco secciones, de `## Planos de
  distribución` hasta justo antes de `## Sistema de recomendación por co-ocurrencia`)
- Modificar: `docs/file_structure.md:215-217`

**Interfaces:**

- Consume: nada; es la primera tarea.
- Produce: los nombres de tabla, columna y constraint que las tareas 5, 6 y 7 transcriben literalmente:
  `layouts(layout_id, owner_id, name, description, layout, grid_cols, grid_rows, creation_date,
  update_date, is_active, is_published, forked_from_layout_id)`,
  `user_layouts(user_id, layout_id, saved_at)`,
  `pois(poi_id, place_id, display_name, site_id, latitude, longitude, full_address, street_name,
  street_number, apartment, city_locality, state_province, postal_code)`,
  `poi_layouts(poi_layout_id, layout_id, poi_id, num_upvotes, linked_at)`,
  `upvotes(user_id, poi_layout_id, created_at)`.

**Los cinco encabezados `##` no cambian de texto.** `## Planos de distribución`, `## Guardados`,
`## Point of Interest`, `## Point of Interest Layouts` y `## Upvotes` se conservan tal cual porque
`docs/arquitectura-de-datos.md:353` enlaza a `#planos-de-distribución` y renombrarlos rompería ese
enlace sin ganar nada. Lo que cambia son los **nombres de tabla** dentro de las secciones: `poi` pasa
a `pois` y `place_layouts` a `poi_layouts`.

- [ ] **Paso 1: Sustituir entera la sección «Planos de distribución»**

Reemplaza desde `## Planos de distribución` hasta la línea anterior a `## Guardados` por:

````markdown
## Planos de distribución

tabla [layouts]

El plano de distribución de un punto de venta. El contenido del plano es el JSON descrito en
[Estructura de datos del plano en formato de texto](#estructura-de-datos-del-plano-en-formato-de-texto);
esta tabla guarda ese JSON y los metadatos que no caben dentro de él. Ver
[RN-30.1](/docs/logica-de-negocio.md#301-propiedad-y-edición-de-un-plano),
[RN-30.2](/docs/logica-de-negocio.md#302-ciclo-de-vida-de-un-plano),
[RN-30.3](/docs/logica-de-negocio.md#303-purga-de-borradores),
[RN-30.4](/docs/logica-de-negocio.md#304-fork-de-un-plano-ajeno) y
[RN-30.5](/docs/logica-de-negocio.md#305-requisito-de-publicación).

| Nombre de atributo      | Tipo de dato  | Tipo de clave    | Constraints                            |
| ----------------------- | ------------- | ---------------- | -------------------------------------- |
| `layout_id`             | SERIAL        | Primary Key      |                                        |
| `owner_id`              | integer       | FK users table   | NULL, ON DELETE SET NULL               |
| `name`                  | varchar(100)  |                  | NOT NULL, DEFAULT `'Plano sin título'` |
| `description`           | varchar(500)  |                  | NULL                                   |
| `layout`                | JSONB         |                  | NOT NULL, DEFAULT `'[]'::jsonb`        |
| `grid_cols`             | smallint      |                  | NOT NULL, DEFAULT 12, CHECK > 0        |
| `grid_rows`             | smallint      |                  | NOT NULL, DEFAULT 12, CHECK > 0        |
| `creation_date`         | timestamp +TZ |                  | NOT NULL                               |
| `update_date`           | timestamp +TZ |                  | NOT NULL                               |
| `is_active`             | bool          |                  | NOT NULL, DEFAULT FALSE                |
| `is_published`          | bool          |                  | NOT NULL, DEFAULT FALSE                |
| `forked_from_layout_id` | integer       | FK layouts table | NULL, ON DELETE SET NULL               |

1. `layout_id`. Tipo de dato: serial. PK. Identificador numérico.
2. `owner_id`. Tipo de dato: int. FK a [users](#usuario) con `ON DELETE SET NULL`. Propietario:
   usuario creador del plano y el único que puede modificarlo, vincularlo o publicarlo
   ([RN-30.1](/docs/logica-de-negocio.md#301-propiedad-y-edición-de-un-plano)). Admite NULL porque
   al borrarse una cuenta el plano se anonimiza en vez de eliminarse: otros usuarios pueden tenerlo
   importado en su biblioteca y lo perderían. Un plano con `owner_id` NULL no lo puede modificar
   nadie. Ver [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta).
3. `name`. Tipo de dato: varchar(100). NOT NULL, con valor por defecto `'Plano sin título'` porque
   el patrón «ID First» crea la fila antes de que el usuario haya escrito nada. Sin nombre, [Tu
   Biblioteca] y el listado de planos de un POI muestran filas indistinguibles entre sí.
4. `description`. Tipo de dato: varchar(500). NULLABLE. Texto libre del autor.
   [RN-70.1](/docs/logica-de-negocio.md#701-anonimización-como-mínimo-exigible) obliga a vaciarlo al
   anonimizar la cuenta: no basta con poner `owner_id` a NULL, porque un campo de texto libre puede
   contener datos personales.
5. `layout`. Tipo de dato: JSONB. NOT NULL, DEFAULT `'[]'::jsonb`. El propio plano en formato de
   texto almacenado en binario. JSONB permite un almacenamiento más eficiente en disco, mayor
   velocidad de recuperación y, a futuro, la indexación de campos dentro del propio JSON. Es NOT
   NULL con valor por defecto por la misma razón que `name`: la fila del ID First se crea con el
   plano vacío, y `'[]'` es un plano vacío válido mientras que NULL no es nada.
6. `grid_cols`. Tipo de dato: smallint. NOT NULL, DEFAULT 12, CHECK > 0. Número de columnas de la
   cuadrícula.
7. `grid_rows`. Tipo de dato: smallint. NOT NULL, DEFAULT 12, CHECK > 0. Número de filas de la
   cuadrícula. Las dimensiones van en columnas propias y no dentro del JSON porque son metadatos del
   lienzo, no elementos del plano, y porque deducirlas del `max(posx + width)` del contenido borra
   las franjas vacías que el autor haya dejado a propósito a la derecha o abajo. El 12 por defecto
   es el número de columnas por defecto de Gridstack.
8. `creation_date`. Tipo de dato: timestamp with time zone. NOT NULL. Fecha de creación de la fila,
   y la que usa la purga de
   [RN-30.3](/docs/logica-de-negocio.md#303-purga-de-borradores).
9. `update_date`. Tipo de dato: timestamp with time zone. NOT NULL. Fecha de la última
   actualización. Ordena [Tu Biblioteca] por lo más recientemente tocado.
10. `is_active`. Tipo de dato: bool. NOT NULL, DEFAULT FALSE. Distingue el borrador purgable del
    plano guardado. Con la dinámica «ID First» la fila nace en FALSE y el botón de guardar la pone
    en TRUE; si nunca se pulsa, la purga se la lleva.
11. `is_published`. Tipo de dato: bool. NOT NULL, DEFAULT FALSE. Distingue el plano privado del
    visible para terceros. Solo pasa a TRUE si el plano tiene al menos un POI vinculado
    ([RN-30.5](/docs/logica-de-negocio.md#305-requisito-de-publicación)). Sustituye al antiguo
    `is_draft`, que se elimina: «sin terminar» y «no publicado» resultaron ser lo mismo en cuanto se
    definió qué hace visible un plano, y de las cuatro combinaciones de los dos booleanos solo tres
    significaban algo.
12. `forked_from_layout_id`. Tipo de dato: int. FK a [layouts](#planos-de-distribución) con
    `ON DELETE SET NULL`. NULLABLE. Autorreferencia que registra de qué plano se copió este, cuando
    nace de la edición de un plano ajeno
    ([RN-30.4](/docs/logica-de-negocio.md#304-fork-de-un-plano-ajeno)). `SET NULL` porque borrar el
    plano original no debe impedirse ni arrastrar a sus copias, que son planos independientes con su
    propio autor.

`is_active` e `is_published` son dos ejes independientes, cada uno con una sola responsabilidad. Un
plano puede estar guardado y privado, guardado y publicado, o ser un borrador; lo que no puede es
estar publicado sin estar guardado, porque publicar es una acción del usuario sobre un plano que ya
existe.

Por razones de velocidad de respuesta se crean índices para lo siguiente:

- `owner_id`, para «todos los planos de los que soy propietario».
- Índice **parcial** sobre `creation_date` con filtro `WHERE NOT is_active`. Es exactamente la fila
  que busca la purga de [RN-30.3](/docs/logica-de-negocio.md#303-purga-de-borradores), y al ser
  parcial deja fuera del índice todos los planos vivos, que son la inmensa mayoría.

[RN-30.5](/docs/logica-de-negocio.md#305-requisito-de-publicación) —publicar exige al menos un POI
vinculado— **no puede ser un CHECK**, porque cruza dos tablas. Se valida en `Tfg.Application` antes
del `UPDATE`.

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar los planos de los que un usuario es propietario.
Datos entrantes: `user_id`
Datos salientes: lista de `layout_id` & `name` & `update_date` & `is_published`
Query 2 - Purga de borradores. Elimina las filas con `is_active` = FALSE y `creation_date` + 1 día
anterior al instante actual. Borrado físico; el `CASCADE` de
[user_layouts](#guardados) arrastra la referencia del propietario. Ver
[RN-30.3](/docs/logica-de-negocio.md#303-purga-de-borradores).
Datos entrantes: void
Datos salientes: void
````

- [ ] **Paso 2: Sustituir entera la sección «Guardados»**

Reemplaza desde `## Guardados` hasta la línea anterior a `## Point of Interest` por:

````markdown
## Guardados

tabla [user_layouts]

Guarda las referencias de los planos que un usuario tiene en [Tu Biblioteca], sean propios o
importados de terceros. Se usa sobre todo para listar los planos de un usuario y después
consultarlos.

| Nombre de atributo | Tipo de dato  | Tipo de clave                 | Constraints                 |
| ------------------ | ------------- | ----------------------------- | --------------------------- |
| `user_id`          | integer       | Primary Key, FK users table   | NOT NULL, ON DELETE CASCADE |
| `layout_id`        | integer       | Primary Key, FK layouts table | NOT NULL, ON DELETE CASCADE |
| `saved_at`         | timestamp +TZ |                               | NOT NULL                    |

1. `user_id`. Tipo de dato: int. PK. FK a [users](#usuario) con `ON DELETE CASCADE`. El `CASCADE`
   es lo que cumple [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta): la referencia de
   biblioteca es un dato personal sin uso estadístico y se elimina físicamente con la cuenta.
2. `layout_id`. Tipo de dato: int. PK. FK a [layouts](#planos-de-distribución) con
   `ON DELETE CASCADE`: sin plano no hay nada a lo que referirse.
3. `saved_at`. Tipo de dato: timestamp with time zone. NOT NULL. Ordena la biblioteca por lo más
   recientemente guardado.

El propietario tiene **siempre** una fila aquí, insertada en la misma transacción que la fila de
[layouts](#planos-de-distribución) durante el ID First. Así [Tu Biblioteca] es una única consulta
sobre esta tabla y no una unión con `layouts.owner_id`, que además dejaría de encontrar los planos
propios en cuanto la cuenta se anonimizase.

La clave primaria va en el orden `(user_id, layout_id)`: su prefijo `user_id` sirve la consulta
principal sin necesidad de un índice adicional. Se crea además un índice sobre `layout_id`, que
necesitan el borrado en cascada y la pregunta inversa «qué usuarios tienen importado este plano»,
la que decide si un plano se borra o se anonimiza en
[RN-70.5](/docs/logica-de-negocio.md#705-borrado-de-un-plano-de-la-biblioteca).

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar la biblioteca de un usuario. JOIN [layouts](#planos-de-distribución) por
`layout_id`, filtrando por `is_active`.
Datos entrantes: `user_id`
Datos salientes: lista de `layout_id` & `name` & `update_date` & `is_published` & si el usuario es
el propietario
````

- [ ] **Paso 3: Sustituir la cabecera y la lista de atributos de «Point of Interest»**

Reemplaza desde `## Point of Interest` hasta la línea anterior a `El modelado `full_address` se
extrae por compatibilidad...` por lo siguiente. **La tabla de compatibilidad con Google Maps y la
subsección `### Posibles futuras mejoras` se conservan intactas**: EC-80.4 prohíbe tocar lo que no
cambia.

````markdown
## Point of Interest

Se usa POI (*point of interest*) para referirse a los lugares reales que pueden tener un plano
vinculado. Sinónimos: *point of sale*, punto de venta, PoS, *salepoint*, *place*.

tabla [pois]

| Nombre de atributo | Tipo de dato     | Tipo de clave  | Constraints                  |
| ------------------ | ---------------- | -------------- | ---------------------------- |
| `poi_id`           | SERIAL           | Primary Key    |                              |
| `place_id`         | varchar(100)     |                | UNIQUE, NULL                 |
| `display_name`     | varchar(150)     |                | NOT NULL                     |
| `site_id`          | integer          | FK sites table | NULL, ON DELETE SET NULL     |
| `latitude`         | double precision |                | NULL, CHECK entre −90 y 90   |
| `longitude`        | double precision |                | NULL, CHECK entre −180 y 180 |
| `full_address`     | varchar(200)     |                | NULL                         |
| `street_name`      | varchar(150)     |                | NULL                         |
| `street_number`    | varchar(20)      |                | NULL                         |
| `apartment`        | varchar(20)      |                | NULL                         |
| `city_locality`    | varchar(100)     |                | NULL                         |
| `state_province`   | varchar(100)     |                | NULL                         |
| `postal_code`      | char(5)          |                | NULL                         |

El nombre de la tabla es plural y su PK es `poi_id`, por coherencia con `users`/`user_id` y
`sites`/`site_id` (EC-20.12).

1. `poi_id`. Tipo de dato: serial. PK.
2. `place_id`. Tipo de dato: varchar(100). UNIQUE, NULLABLE. Identificador único de un punto de
   interés definido por la API de Google Maps, conocido como `Place ID`: una cadena alfanumérica.
   Preferible su existencia; nulo cuando el punto de interés no está registrado en Google Maps. El
   UNIQUE impide que el mismo local entre dos veces y parta sus planos entre dos filas que
   representan el mismo lugar del mundo. En PostgreSQL un índice UNIQUE admite varios NULL, así que
   no hace falta declararlo parcial: los POIs personalizados, sin `place_id`, conviven sin chocar
   entre sí.
3. `display_name`. Tipo de dato: varchar(150). NOT NULL. Nombre del sitio, por ejemplo «Gadis
   Alfonso Molina». Lo devuelve la API de Maps; si el POI es personalizado, lo escribe el usuario.
   Sin él, el listado de planos de un POI enseña una dirección postal en vez de un supermercado.
4. `site_id`. Tipo de dato: int. FK a [sites](#centros-compatibles) con `ON DELETE SET NULL`.
   NULLABLE. Ata el local físico a la cadena con escaneo de precios: el Gadis de Alfonso Molina
   pertenece a la cadena Gadis, que es la que tiene catálogo en línea. Es el único punto que une el
   subsistema de planos con el de precios. `SET NULL` porque el local sigue existiendo aunque se
   retire el sitio del scraping.
5. `latitude`. Tipo de dato: double precision. NULLABLE. CHECK entre −90 y 90.
6. `longitude`. Tipo de dato: double precision. NULLABLE. CHECK entre −180 y 180. Las coordenadas
   sitúan los POIs personalizados y permiten pintar los pines del mapa embebido. La
   [vinculación](/docs/dise%C3%B1o-tfg.md#funcionalidades-usuario-planos) contempla explícitamente
   «coordenadas aproximadas» como alternativa cuando el sitio no está en Maps.
7. `full_address`. Tipo de dato: varchar(200). NULLABLE. Dirección del punto de venta. Puede ser
   nulo cuando el usuario indica un POI de Google Maps: la API devuelve la dirección física en la
   mayoría de los casos, pero no obligatoriamente en todos.
8. `street_name`. Tipo de dato: varchar(150). NULLABLE. Nombre de la calle.
9. `street_number`. Tipo de dato: varchar(20). NULLABLE. Número de portal. Es `varchar` y no
   numérico porque «s/n», «12-14» y «3 bis» son numeraciones reales y frecuentes.
10. `apartment`. Tipo de dato: varchar(20). NULLABLE. El piso, si hiciera falta.
11. `city_locality`. Tipo de dato: varchar(100). NULLABLE. Ciudad o localidad.
12. `state_province`. Tipo de dato: varchar(100). NULLABLE. Provincia. Los 100 caracteres no son
    generosidad: «Santa Cruz de Tenerife» son 22 y el varchar(20) anterior no la admitía.
13. `postal_code`. Tipo de dato: char(5). NULLABLE. Código postal. Es una cadena de cinco dígitos y
    no un número: el `smallint` anterior desbordaba a partir de Asturias (33xxx, con el techo de
    `int2` en 32 767) y perdía el cero inicial de Álava (01001) y Barcelona (08001).

Dos CHECK convierten en constraint lo que el documento pedía en prosa:

- `place_id IS NOT NULL OR full_address IS NOT NULL`. Es el «se prevendrá que haya entradas
  vacías»: si el usuario no localiza el sitio en el mapa embebido, tiene que escribir la dirección a
  mano.
- `(latitude IS NULL) = (longitude IS NULL)`. Media coordenada no es una coordenada.

Por razones de velocidad de respuesta se crea un índice sobre `site_id`.

**No se usa PostGIS.** La búsqueda por cercanía del mapa se resuelve con un filtro de caja sobre
`latitude` y `longitude`; una búsqueda geoespacial de verdad sería una dependencia nueva
([EC-80.3](/docs/CODING_STANDARDS.md)) para un problema que aún no tenemos.

Como mínimos indispensables no se implementan parseos automáticos de direcciones —al usuario se le
piden los datos en campos separados y se guardan juntos en `full_address`—, ni normalizadores de
direcciones, ni verificaciones con servicios externos.

Queries útiles más allá de los básicos CRUD:
Query 1 - Localizar un POI por su identificador de Google Maps.
Datos entrantes: `place_id`
Datos salientes: `poi_id` | void
Query 2 - Recuperar los POIs dentro de una caja geográfica, para pintar el mapa embebido.
Datos entrantes: latitud y longitud mínimas y máximas
Datos salientes: lista de `poi_id` & `display_name` & `latitude` & `longitude`
````

- [ ] **Paso 4: Sustituir entera la sección «Point of Interest Layouts»**

Reemplaza desde `## Point of Interest Layouts` hasta la línea anterior a `## Upvotes` por:

````markdown
## Point of Interest Layouts

tabla [poi_layouts]

Guarda la relación entre un plano y el punto de venta que esquematiza. Un plano tiene una relación 1
a N con los POIs, y un POI una relación 0 a N con los planos. El nombre de la tabla y el de su PK
siguen la convención EC-20.12; el `place_layouts` anterior ni era plural respecto de su concepto ni
casaba con su propia clave ajena, que es `poi_id`. Ver
[RN-40.1](/docs/logica-de-negocio.md#401-vinculación-de-un-plano-a-un-poi).

| Nombre de atributo | Tipo de dato  | Tipo de clave    | Constraints                    |
| ------------------ | ------------- | ---------------- | ------------------------------ |
| `poi_layout_id`    | SERIAL        | Primary Key      |                                |
| `layout_id`        | integer       | FK layouts table | NOT NULL, ON DELETE CASCADE    |
| `poi_id`           | integer       | FK pois table    | NOT NULL, ON DELETE CASCADE    |
| `num_upvotes`      | integer       |                  | NOT NULL, DEFAULT 0, CHECK ≥ 0 |
| `linked_at`        | timestamp +TZ |                  | NOT NULL                       |

1. `poi_layout_id`. Tipo de dato: serial. PK. Es lo que referencian los
   [upvotes](#upvotes), porque lo que se vota es el par y no el plano suelto.
2. `layout_id`. Tipo de dato: int. FK a [layouts](#planos-de-distribución) con
   `ON DELETE CASCADE`. NOT NULL.
3. `poi_id`. Tipo de dato: int. FK a [pois](#point-of-interest) con `ON DELETE CASCADE`. NOT NULL.
   Ambas claves ajenas borran en cascada: la vinculación no significa nada sin sus dos extremos.
4. `num_upvotes`. Tipo de dato: integer. NOT NULL, DEFAULT 0, CHECK ≥ 0. Número de votos, para
   ofrecer una forma rápida y visual de los planos mejor valorados y para ordenar el listado. Pasa
   de `smallint` a `integer`: quitar el techo de 32 767 cuesta dos bytes por fila. Es un contador
   desnormalizado y lo mantiene `Tfg.Application` en la misma transacción que la escritura del voto;
   el CHECK convierte en error inmediato lo que sería una deriva silenciosa. Ver
   [RN-40.2](/docs/logica-de-negocio.md#402-upvote-único-por-usuario-y-par).
5. `linked_at`. Tipo de dato: timestamp with time zone. NOT NULL. Momento de la vinculación.

`UNIQUE (layout_id, poi_id)`: un par plano-POI se vincula una sola vez. Sin él nada impedía
duplicar la vinculación y partir los votos del mismo plano en el mismo local entre dos filas.

Por razones de velocidad de respuesta se crean índices para lo siguiente:

- `(poi_id, num_upvotes DESC)`. Es la consulta principal del subsistema —los planos de un POI
  ordenados por valoración— y la sirve entera desde el índice, sin ordenación en memoria.
- El propio `UNIQUE (layout_id, poi_id)` sirve, por su prefijo, el sentido inverso —las
  vinculaciones de un plano— y la comprobación de
  [RN-30.5](/docs/logica-de-negocio.md#305-requisito-de-publicación) antes de publicar. No hace
  falta un índice aparte sobre `layout_id`.

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar los planos publicados de un POI, ordenados por valoración. JOIN
[layouts](#planos-de-distribución) por `layout_id`, filtrando por `is_published`.
Datos entrantes: `poi_id`
Datos salientes: lista de `poi_layout_id` & `layout_id` & `name` & `num_upvotes`
Query 2 - Comprobar si un plano tiene alguna vinculación, antes de publicarlo.
Datos entrantes: `layout_id`
Datos salientes: booleano
````

- [ ] **Paso 5: Sustituir entera la sección «Upvotes»**

Reemplaza desde `## Upvotes` hasta la línea anterior a `## Sistema de recomendación por
co-ocurrencia` por:

````markdown
## Upvotes

tabla [upvotes]

De uso principalmente de lectura: es más probable consultar si un usuario ha votado que registrar un
voto nuevo. Al valorar el par plano-POI y no el plano suelto, un mismo plano puede resultar preciso
para un POI y no para otro.

| Nombre de atributo | Tipo de dato  | Tipo de clave                     | Constraints                 |
| ------------------ | ------------- | --------------------------------- | --------------------------- |
| `user_id`          | integer       | Primary Key, FK users table       | NOT NULL, ON DELETE CASCADE |
| `poi_layout_id`    | integer       | Primary Key, FK poi_layouts table | NOT NULL, ON DELETE CASCADE |
| `created_at`       | timestamp +TZ |                                   | NOT NULL                    |

1. `user_id`. Tipo de dato: int. PK. FK a [users](#usuario) con `ON DELETE CASCADE`. A diferencia
   de las listas y los planos, el upvote se elimina con la cuenta y no se anonimiza: es una opinión
   atribuida a una persona, no un dato agregado que se pueda conservar sin autor. Sin autor no se
   puede garantizar que un par plano-POI no acumule votos de la misma cuenta. La valoración de los
   pares afectados baja en consecuencia, y es el comportamiento correcto. Ver
   [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta).
2. `poi_layout_id`. Tipo de dato: int. PK. FK a
   [poi_layouts](#point-of-interest-layouts) con `ON DELETE CASCADE`: sin vinculación no hay nada
   que valorar.
3. `created_at`. Tipo de dato: timestamp with time zone. NOT NULL. Momento del voto.

La clave primaria compuesta es la que garantiza
[RN-40.2](/docs/logica-de-negocio.md#402-upvote-único-por-usuario-y-par): un voto por usuario y par.

[RN-40.3](/docs/logica-de-negocio.md#403-un-usuario-no-vota-su-propio-plano) —no votar el plano
propio— **no puede ser un CHECK**: para conocer al propietario hay que atravesar
[poi_layouts](#point-of-interest-layouts) hasta [layouts](#planos-de-distribución). Se valida en
`Tfg.Application`, igual que RN-30.5.

El orden de la PK es `(user_id, poi_layout_id)`. Las tres operaciones que existen son: «¿ha votado
este usuario este par?», que usa las dos columnas y es indiferente al orden; «todos los votos de un
usuario»; y el decremento en bloque del borrado de cuenta. Las dos últimas necesitan `user_id` de
prefijo. Se crea además un índice sobre `poi_layout_id`, para el borrado en cascada y para recontar.

El contador `num_upvotes` de [poi_layouts](#point-of-interest-layouts) lo mantiene
`Tfg.Application` en la misma transacción que la escritura del voto:

```sql
-- Dar upvote
INSERT INTO upvotes (user_id, poi_layout_id, created_at) VALUES ($1, $2, now());
UPDATE poi_layouts SET num_upvotes = num_upvotes + 1 WHERE poi_layout_id = $2;

-- Retirar upvote
DELETE FROM upvotes WHERE user_id = $1 AND poi_layout_id = $2;
UPDATE poi_layouts SET num_upvotes = num_upvotes - 1 WHERE poi_layout_id = $2;
```

El único camino que la aplicación no ve fila a fila es el `ON DELETE CASCADE` del borrado de cuenta.
Se resuelve borrando los upvotes **explícitamente antes** que el usuario, dentro de la transacción
atómica que [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta) ya exige:

```sql
-- Borrado de cuenta, en la transacción que ya existe
UPDATE poi_layouts pl
   SET num_upvotes = pl.num_upvotes - d.c
  FROM (SELECT poi_layout_id, COUNT(*) AS c
          FROM upvotes WHERE user_id = $1
         GROUP BY poi_layout_id) d
 WHERE pl.poi_layout_id = d.poi_layout_id;
DELETE FROM upvotes WHERE user_id = $1;
-- ... el resto del borrado de cuenta ...
DELETE FROM users WHERE user_id = $1;
```

Así el `CASCADE` queda como red de seguridad que nunca llega a disparar, y la regla vive en
`Application` y no en la base de datos.

Queries útiles más allá de los básicos CRUD:
Query 1 - Comprobar si un usuario ha votado un par plano-POI.
Datos entrantes: `user_id` & `poi_layout_id`
Datos salientes: booleano
Query 2 - Recuperar todos los pares que un usuario ha votado, para pintar el estado del botón en el
listado de un POI.
Datos entrantes: `user_id`
Datos salientes: lista de `poi_layout_id`
````

- [ ] **Paso 6: Actualizar las dos líneas de `file_structure.md`**

En `docs/file_structure.md`, dentro del árbol de `Tfg.Domain`, sustituye estas dos líneas:

```text
│   │   ├── Layouts/                # Layout, LayoutCell, SectionType — invariantes del plano
```

```text
│   │   ├── PointsOfSale/
```

por:

```text
│   │   ├── Layouts/                # Layout, UserLayout, PoiLayout, Upvote (RN-30, RN-40)
```

```text
│   │   ├── PointsOfSale/           # Site, UserSite, Poi
```

`LayoutCell` y `SectionType` desaparecen del comentario porque son los tipos de la validación del
JSON del plano, que es la etapa 2: nombrarlos aquí prometería ficheros que este plan no crea.

- [ ] **Paso 7: Comprobar que no queda ninguna referencia a los nombres viejos ni ningún enlace roto**

```bash
grep -n "place_layouts\|place_layout_id\|is_draft\|tabla \[poi\]" docs/arquitectura-de-datos.md
grep -rn "/Documentacion/" docs/arquitectura-de-datos.md docs/file_structure.md
grep -n "planos-de-distribución\|#guardados\|#point-of-interest\|#upvotes" docs/arquitectura-de-datos.md
```

Esperado: los dos primeros `grep`, **sin resultados**. El tercero devuelve los enlaces internos
nuevos y el de la línea ~353 (`shopping_lists` frente a `layouts`), que sigue resolviendo porque el
encabezado `## Planos de distribución` no ha cambiado de texto.

Comprueba también que los anclajes a los que apuntan los enlaces nuevos van a existir de verdad tras
la tarea 2. Los *slugs* GFM que este paso ha escrito son:
`#301-propiedad-y-edición-de-un-plano`, `#302-ciclo-de-vida-de-un-plano`,
`#303-purga-de-borradores`, `#304-fork-de-un-plano-ajeno`, `#305-requisito-de-publicación`,
`#401-vinculación-de-un-plano-a-un-poi`, `#402-upvote-único-por-usuario-y-par`,
`#403-un-usuario-no-vota-su-propio-plano`, `#705-borrado-de-un-plano-de-la-biblioteca`.
Anótalos: la tarea 2 tiene que producir exactamente esos encabezados.

- [ ] **Paso 8: Commit**

```bash
git add docs/arquitectura-de-datos.md docs/file_structure.md
git commit -m "Modelado de datos de planos, POIs, biblioteca y valoraciones"
```

---
## Tarea 2: Las reglas de negocio en `logica-de-negocio.md`

**Ficheros:**

- Modificar: `docs/logica-de-negocio.md` (dos decenas nuevas entre RN-20 y RN-70, una regla nueva al
  final de RN-70, y el retoque de RN-70.2)

**Interfaces:**

- Consume: los nombres de tabla y columna que fijó la tarea 1.
- Produce: los nueve encabezados cuyos *slugs* enlazó la tarea 1, y los identificadores `RN-30.1` a
  `RN-30.5`, `RN-40.1` a `RN-40.3` y `RN-70.5`, que las tareas 3, 5 y 7 citan.

Hoy **no existe ninguna regla de negocio de planos**: ni RN-30 ni RN-40. Se abren las dos decenas
siguiendo la `## Plantilla` del final del documento, con la misma estructura que RN-70.

- [ ] **Paso 1: Insertar la decena RN-30 entre `### 20.5 Revocación de sesión` y `## RN-70 Retención y borrado de datos`**

````markdown
## RN-30 Planos de distribución

Reglas sobre quién puede hacer qué con un plano y en qué estado está. El plano es el único objeto
del sistema que un usuario crea y otros consumen, así que las reglas de esta decena giran alrededor
de una tensión: el autor conserva el control de lo que escribió, y quien lo importa necesita poder
usarlo y adaptarlo sin destruir el original.

### 30.1 Propiedad y edición de un plano

**ID**: RN-30.1
**Nombre**: Propiedad y edición de un plano.
**Categoría**: Planos de distribución.
**Descripción**: Un plano solo lo puede modificar, vincular o publicar el usuario que figura como su propietario. Un plano sin propietario no lo puede modificar nadie.

**Condiciones de validación**:

1. El usuario que solicita la operación está autenticado.
2. El `owner_id` del plano coincide con el identificador del usuario solicitante.

**Acciones del sistema (salidas)**:

- Si se cumplen 1 y 2, el sistema aplica la operación solicitada y actualiza `update_date`.
- Si no se cumple 2, el sistema rechaza la operación. Sobre un plano ajeno la interfaz no ofrece editar, sino la copia de [RN-30.4](#304-fork-de-un-plano-ajeno).
- Un plano con `owner_id` NULL —anonimizado por [RN-70.2](#702-borrado-de-cuenta)— no supera nunca la condición 2, porque en SQL nada es igual a `NULL`. Sigue siendo visible y utilizable por quien lo tenga importado, pero es inmodificable para siempre. Quien quiera cambiarlo hace un *fork*.
- La regla cubre las tres operaciones de escritura sobre el plano: editar su contenido y sus metadatos, vincularlo a un POI y publicarlo.

**Trazabilidad**:

- [CU-08](/docs/especificacion-funcional.md#cu-08-edición-de-un-plano-propio) Edición de un plano propio.
- [CU-10](/docs/especificacion-funcional.md#cu-10-vinculación-de-un-plano-a-un-poi) Vinculación de un plano a un POI.
- [CU-11](/docs/especificacion-funcional.md#cu-11-publicación-de-un-plano) Publicación de un plano.

### 30.2 Ciclo de vida de un plano

**ID**: RN-30.2
**Nombre**: Ciclo de vida de un plano.
**Categoría**: Planos de distribución.
**Descripción**: El estado de un plano lo describen dos booleanos independientes: `is_active` distingue el borrador purgable del plano guardado, e `is_published` distingue el plano privado del visible para terceros.

**Condiciones de validación**:

1. Un plano recién creado por el patrón «ID First» tiene `is_active` = FALSE e `is_published` = FALSE.
2. Un plano que el usuario ha guardado explícitamente tiene `is_active` = TRUE.
3. Un plano visible para terceros tiene `is_active` = TRUE e `is_published` = TRUE.

**Acciones del sistema (salidas)**:

- El sistema no permite publicar un plano con `is_active` = FALSE: publicar es una acción del usuario sobre un plano que ya ha decidido conservar. De las cuatro combinaciones posibles de los dos booleanos, esa es la única que no significa nada.
- Un plano con `is_active` = TRUE e `is_published` = FALSE es un plano privado: solo lo ve quien lo tenga en [Tu Biblioteca], que mientras no se publique es únicamente su propietario. Puede estar vinculado a POIs sin ser visible en ellos.
- Los dos ejes son independientes a propósito. Vincular y publicar tienen que poder separarse, para que el autor prepare la vinculación antes de exponer el plano. Esta regla sustituye al antiguo par `is_active`/`is_draft`, en el que «sin terminar» y «no publicado» eran lo mismo.

**Trazabilidad**:

- [CU-07](/docs/especificacion-funcional.md#cu-07-creación-de-un-plano) Creación de un plano.
- [CU-11](/docs/especificacion-funcional.md#cu-11-publicación-de-un-plano) Publicación de un plano.
- [CU-16](/docs/especificacion-funcional.md#cu-16-listado-de-planos-de-un-poi) Listado de planos de un POI.

### 30.3 Purga de borradores

**ID**: RN-30.3
**Nombre**: Purga de borradores.
**Categoría**: Planos de distribución.
**Descripción**: Los planos que se crearon al entrar en el editor y nunca llegaron a guardarse se eliminan físicamente pasado un día.

**Condiciones de validación**:

1. El plano tiene `is_active` = FALSE.
2. Su `creation_date` más un día es anterior al instante actual.

**Acciones del sistema (salidas)**:

- Si se cumplen 1 y 2, el sistema elimina físicamente la fila de `layouts`. El `ON DELETE CASCADE` de `user_layouts` arrastra la referencia de [Tu Biblioteca] del propietario, y el de `poi_layouts` cualquier vinculación que hubiera llegado a crearse.
- La purga se ejecuta a diario desde el mismo proceso en segundo plano que el escaneo de precios y que [RN-70.4](#704-purga-de-sesiones-caducadas). No introduce infraestructura nueva.
- Aquí no se anonimiza: [RN-70.1](#701-anonimización-como-mínimo-exigible) no aplica porque un borrador que nunca se guardó no contiene información que el sistema necesite conservar.
- Es el precio del patrón «ID First»: cada entrada en el editor deja una fila, y la mayoría no llegan a guardarse.

**Trazabilidad**:

- No la invoca ningún caso de uso: es un proceso periódico del sistema. La origina [CU-07](/docs/especificacion-funcional.md#cu-07-creación-de-un-plano), que es quien crea las filas que esta regla limpia.

### 30.4 Fork de un plano ajeno

**ID**: RN-30.4
**Nombre**: Fork de un plano ajeno.
**Categoría**: Planos de distribución.
**Descripción**: Cuando un usuario edita un plano del que no es propietario, el sistema no modifica el original: crea una copia con el editor como propietario y deja registrada su procedencia.

**Condiciones de validación**:

1. El usuario tiene el plano en [Tu Biblioteca].
2. El usuario no es el propietario del plano, según [RN-30.1](#301-propiedad-y-edición-de-un-plano).
3. El usuario solicita editarlo.

**Acciones del sistema (salidas)**:

- Si se cumplen 1, 2 y 3, el sistema inserta una fila nueva en `layouts` con el JSON, el nombre, la descripción y las dimensiones copiados del original, `owner_id` igual al usuario que edita, `forked_from_layout_id` igual al plano original, `is_active` = TRUE e `is_published` = FALSE.
- La fila de `user_layouts` del usuario pasa a apuntar a la copia: quien hace *fork* deja de tener el original en su biblioteca y pasa a tener el suyo.
- La copia **no** hereda las vinculaciones ni los upvotes del original. Los votos valoran la precisión de un plano concreto en un local concreto, y la copia todavía no ha sido valorada por nadie.
- El original conserva intactos su propietario, sus vinculaciones y sus votos.
- Si el plano original se elimina más adelante, `forked_from_layout_id` queda a NULL por el `ON DELETE SET NULL` de la autorreferencia. La copia es un plano independiente y no se ve afectada.

**Trazabilidad**:

- [CU-09](/docs/especificacion-funcional.md#cu-09-fork-de-un-plano-de-terceros) Fork de un plano de terceros.

### 30.5 Requisito de publicación

**ID**: RN-30.5
**Nombre**: Requisito de publicación.
**Categoría**: Planos de distribución.
**Descripción**: Un plano solo se puede publicar si está vinculado al menos a un punto de venta.

**Condiciones de validación**:

1. El usuario es el propietario del plano, según [RN-30.1](#301-propiedad-y-edición-de-un-plano).
2. El plano tiene `is_active` = TRUE.
3. Existe al menos una fila de `poi_layouts` con el `layout_id` del plano.

**Acciones del sistema (salidas)**:

- Si se cumplen 1, 2 y 3, el sistema actualiza `is_published` a TRUE y el plano pasa a aparecer en el listado de todos los POIs a los que está vinculado.
- Si no se cumple 3, el sistema rechaza la publicación e invita al usuario a vincular el plano, según [RN-40.1](#401-vinculación-de-un-plano-a-un-poi). Un plano publicado sin POI sería invisible: el único listado que muestra planos de terceros es el de un POI.
- Esta condición **no se puede expresar como CHECK** en la base de datos, porque cruza `layouts` con `poi_layouts`. Se valida en `Tfg.Application` antes del `UPDATE`.
- Al desvincular el último POI de un plano publicado, el sistema pone `is_published` a FALSE en la misma transacción, para no dejar el plano en ese mismo estado invisible.

**Trazabilidad**:

- [CU-11](/docs/especificacion-funcional.md#cu-11-publicación-de-un-plano) Publicación de un plano.
- [CU-10](/docs/especificacion-funcional.md#cu-10-vinculación-de-un-plano-a-un-poi) Vinculación de un plano a un POI, que la aplica al desvincular.

## RN-40 Vinculación y valoración

Reglas sobre la relación entre un plano y el local real que esquematiza, y sobre cómo los usuarios
valoran esa relación. Lo que se valora es siempre el par plano-POI y nunca el plano suelto: un mismo
plano puede ser preciso para un supermercado de una cadena y no serlo para otro.

### 40.1 Vinculación de un plano a un POI

**ID**: RN-40.1
**Nombre**: Vinculación de un plano a un POI.
**Categoría**: Vinculación y valoración.
**Descripción**: Solo el propietario de un plano lo vincula y lo desvincula de un punto de venta. Cualquier usuario autenticado puede dar de alta un punto de venta.

**Condiciones de validación**:

1. El usuario es el propietario del plano, según [RN-30.1](#301-propiedad-y-edición-de-un-plano).
2. El POI existe en `pois`, o el usuario aporta los datos para crearlo.
3. No existe ya una fila de `poi_layouts` para ese par plano-POI.

**Acciones del sistema (salidas)**:

- Si se cumplen 1, 2 y 3, el sistema inserta la fila de `poi_layouts` con `num_upvotes` = 0 y `linked_at` al instante actual.
- Si no se cumple 3, el sistema devuelve un conflicto y no un error de servidor: el `UNIQUE (layout_id, poi_id)` es quien lo detecta, y ese caso está previsto.
- La vinculación **no** hace visible el plano. Un plano privado puede estar vinculado; lo que lo expone es [RN-30.5](#305-requisito-de-publicación).
- La restricción de la condición 1 es deliberada: a qué locales corresponde un plano es una afirmación de su autor sobre lo que dibujó, no un dato colaborativo.
- Un POI, en cambio, es un hecho del mundo y no propiedad de nadie: lo puede crear cualquier usuario autenticado. Si el local está en Google Maps, el `place_id` es único y el `UNIQUE` de la columna impide que el mismo local entre dos veces. Dos POIs personalizados con la misma dirección escrita de distinta forma no se detectan: es el precio asumido de no normalizar direcciones.
- Al desvincular, el sistema elimina la fila de `poi_layouts` y, por el `ON DELETE CASCADE`, los upvotes de ese par. Si era la última vinculación de un plano publicado, aplica además [RN-30.5](#305-requisito-de-publicación).

**Trazabilidad**:

- [CU-10](/docs/especificacion-funcional.md#cu-10-vinculación-de-un-plano-a-un-poi) Vinculación de un plano a un POI.

### 40.2 Upvote único por usuario y par

**ID**: RN-40.2
**Nombre**: Upvote único por usuario y par.
**Categoría**: Vinculación y valoración.
**Descripción**: Un usuario autenticado emite como máximo un voto por cada par plano-POI, y puede retirarlo.

**Condiciones de validación**:

1. El usuario está autenticado.
2. Existe la fila de `poi_layouts` que se quiere votar.
3. No existe ya una fila de `upvotes` para ese usuario y ese `poi_layout_id`.

**Acciones del sistema (salidas)**:

- Si se cumplen 1, 2 y 3, el sistema inserta la fila de `upvotes` e incrementa en uno el `num_upvotes` de la vinculación, en la misma transacción.
- Si no se cumple 3, el voto ya existe y la acción del usuario es retirarlo: el sistema elimina la fila de `upvotes` y decrementa `num_upvotes` en uno, también en la misma transacción.
- La clave primaria compuesta `(user_id, poi_layout_id)` es lo que garantiza la unicidad; no se delega en una comprobación previa, que sería susceptible de carrera.
- Antes de decrementar, el sistema comprueba que el `DELETE` afectó a una fila. Retirar un voto que no existe no debe restar de más.
- `num_upvotes` es un contador desnormalizado y lo mantiene `Tfg.Application`, nunca un *trigger*. El único camino que la aplicación no vería fila a fila es el borrado en cascada de una cuenta, y por eso [RN-70.2](#702-borrado-de-cuenta) obliga a borrar los upvotes explícitamente antes que el usuario. El CHECK `num_upvotes >= 0` convierte en error inmediato cualquier deriva que se escape.

**Trazabilidad**:

- [CU-17](/docs/especificacion-funcional.md#cu-17-upvote-y-retirada-de-upvote) Upvote y retirada de upvote.
- [CU-05](/docs/especificacion-funcional.md#cu-05-borrado-de-cuenta) Borrado de cuenta, que decrementa los contadores a través de [RN-70.2](#702-borrado-de-cuenta).

### 40.3 Un usuario no vota su propio plano

**ID**: RN-40.3
**Nombre**: Un usuario no vota su propio plano.
**Categoría**: Vinculación y valoración.
**Descripción**: El propietario de un plano no puede votar ninguna de sus vinculaciones.

**Condiciones de validación**:

1. El usuario que vota es el `owner_id` del plano al que pertenece la vinculación.

**Acciones del sistema (salidas)**:

- Si se cumple 1, el sistema rechaza el voto. La interfaz no ofrece el botón sobre los planos propios.
- La condición **no se puede expresar como CHECK** en la base de datos: para conocer al propietario hay que atravesar `poi_layouts` hasta `layouts`, y un CHECK solo ve su propia fila. Se valida en `Tfg.Application`, igual que [RN-30.5](#305-requisito-de-publicación).
- La regla no aplica a un plano anonimizado ni a uno importado tras un *fork*: en el primero no hay propietario que pueda votarse a sí mismo, y en el segundo el original y la copia son planos distintos con vinculaciones distintas.

**Trazabilidad**:

- [CU-17](/docs/especificacion-funcional.md#cu-17-upvote-y-retirada-de-upvote) Upvote y retirada de upvote.
````

- [ ] **Paso 2: Añadir RN-70.5 al final de `## RN-70 Retención y borrado de datos`**

Va justo después de `### 70.4 Purga de sesiones caducadas` y antes de `## RN-SEG`:

````markdown
### 70.5 Borrado de un plano de la biblioteca

**ID**: RN-70.5
**Nombre**: Borrado de un plano de la biblioteca.
**Categoría**: Retención y borrado de datos.
**Descripción**: Quitar un plano de [Tu Biblioteca] elimina siempre la referencia del usuario al plano. El plano en sí solo se elimina cuando nadie más lo tiene y nadie más puede llegar a él.

**Condiciones de validación**:

1. El usuario tiene el plano en [Tu Biblioteca] y solicita quitarlo.
2. El usuario es el propietario del plano.
3. El plano tiene `is_published` = FALSE.
4. Ningún otro usuario tiene el plano en su biblioteca.

**Acciones del sistema (salidas)**:

- Si se cumple 1, el sistema elimina la fila de `user_layouts` de ese usuario y ese plano. Para un plano importado esto es todo: el plano de otro no se toca.
- Si se cumplen además 2, 3 y 4, el sistema elimina físicamente el plano. Los `ON DELETE CASCADE` arrastran sus vinculaciones y, a través de ellas, sus upvotes.
- Si se cumple 2 pero no 3, el plano sobrevive con su propietario intacto aunque este lo quite de su biblioteca: está publicado, otros usuarios pueden tenerlo importado o llegar a él desde el listado de un POI, y borrarlo se lo quitaría de las manos.
- Aquí no se anonimiza. [RN-70.1](#701-anonimización-como-mínimo-exigible) exige la anonimización solo cuando eliminar el dato destruiría información que el sistema necesita conservar, y un plano no publicado que solo tenía su autor no la contiene: nadie más lo ha visto nunca.
- Esta acción resuelve la pregunta que `diseño-tfg.md` dejaba abierta sobre qué ocurre con un plano borrado por el usuario.

**Trazabilidad**:

- [CU-13](/docs/especificacion-funcional.md#cu-13-borrado-de-un-plano-de-tu-biblioteca) Borrado de un plano de [Tu Biblioteca].
- [CU-05](/docs/especificacion-funcional.md#cu-05-borrado-de-cuenta) Borrado de cuenta, que aplica el mismo criterio a través de [RN-70.2](#702-borrado-de-cuenta).
````

- [ ] **Paso 3: Retocar RN-70.2 en los tres puntos que pide la especificación**

En `### 70.2 Borrado de cuenta`, sustituye el punto 1 de **Condiciones de validación**:

```markdown
1. Se eliminan físicamente, por ser datos personales sin uso estadístico: la entrada de `users`,
   sus sesiones y los tokens de refresco de estas (`sessions` y `refresh_tokens`), sus
   suscripciones a puntos de venta, las referencias de los planos que tuviera guardados en [Tu
   Biblioteca] y sus upvotes.
```

por:

```markdown
1. Se eliminan físicamente, por ser datos personales sin uso estadístico: la entrada de `users`,
   sus sesiones y los tokens de refresco de estas (`sessions` y `refresh_tokens`), sus
   suscripciones a puntos de venta, las referencias de los planos que tuviera guardados en [Tu
   Biblioteca] (`user_layouts`) y sus upvotes (`upvotes`).
```

Añade después del punto 3, como puntos 4 y 5:

```markdown
4. Los upvotes se eliminan **antes** que la entrada de `users`, y en la misma transacción se
   decrementa el `num_upvotes` de cada vinculación afectada. El `ON DELETE CASCADE` de
   `upvotes.user_id` queda como red de seguridad que no debe llegar a dispararse: si lo hiciera,
   los contadores quedarían por encima del número real de votos, porque un borrado en cascada no
   pasa por la aplicación.
5. El número de usuarios que tienen cada plano en su biblioteca se cuenta **antes** de eliminar las
   filas de `user_layouts` del usuario que se va. Después ya no se distingue «nadie más lo tenía»
   de «solo lo tenía él».
```

Sustituye la acción de salida que hoy dice:

```markdown
- El plano se anonimiza y no se elimina porque otros usuarios pueden tenerlo importado en su biblioteca. Un plano con `owner_id` NULL no lo puede modificar nadie.
```

por:

```markdown
- El plano se anonimiza y no se elimina porque otros usuarios pueden tenerlo importado en su biblioteca. Anonimizar un plano es poner a NULL su `owner_id` y vaciar su `description`, que es texto libre y puede contener datos personales. Un plano con `owner_id` NULL no lo puede modificar, vincular ni publicar nadie ([RN-30.1](#301-propiedad-y-edición-de-un-plano)).
- Dos clases de plano se eliminan físicamente en vez de anonimizarse, por aplicación de [RN-70.1](#701-anonimización-como-mínimo-exigible): los borradores (`is_active` = FALSE), que nunca llegaron a guardarse, y los planos no publicados que ningún otro usuario tiene en su biblioteca. Un plano así, con `owner_id` a NULL, no aparecería en ninguna consulta del sistema —no está en el listado de ningún POI porque no está publicado, y no está en ninguna biblioteca—: anonimizarlo solo dejaría una fila invisible e inmodificable para siempre. Es el mismo criterio que aplica [RN-70.5](#705-borrado-de-un-plano-de-la-biblioteca) cuando el propietario quita el plano de su biblioteca estando vivo.
```

- [ ] **Paso 4: Comprobar que las nueve reglas existen y que sus anclas coinciden con los enlaces de la tarea 1**

```bash
grep -n "^### 30\.\|^### 40\.\|^### 70\.5\|^## RN-30\|^## RN-40" docs/logica-de-negocio.md
grep -rn "/Documentacion/" docs/logica-de-negocio.md
```

Esperado del primero: `## RN-30 Planos de distribución`, `### 30.1` … `### 30.5`,
`## RN-40 Vinculación y valoración`, `### 40.1` … `### 40.3`, `### 70.5 Borrado de un plano de la
biblioteca`. Del segundo: **sin resultados**.

Comprueba después que cada uno de los nueve enlaces que escribió la tarea 1 resuelve. El *slug* GFM
se obtiene pasando el encabezado a minúsculas, eliminando los puntos y sustituyendo los espacios por
guiones; las tildes y la `ñ` se conservan:

| Encabezado | *Slug* esperado |
|---|---|
| `### 30.1 Propiedad y edición de un plano` | `#301-propiedad-y-edición-de-un-plano` |
| `### 30.2 Ciclo de vida de un plano` | `#302-ciclo-de-vida-de-un-plano` |
| `### 30.3 Purga de borradores` | `#303-purga-de-borradores` |
| `### 30.4 Fork de un plano ajeno` | `#304-fork-de-un-plano-ajeno` |
| `### 30.5 Requisito de publicación` | `#305-requisito-de-publicación` |
| `### 40.1 Vinculación de un plano a un POI` | `#401-vinculación-de-un-plano-a-un-poi` |
| `### 40.2 Upvote único por usuario y par` | `#402-upvote-único-por-usuario-y-par` |
| `### 40.3 Un usuario no vota su propio plano` | `#403-un-usuario-no-vota-su-propio-plano` |
| `### 70.5 Borrado de un plano de la biblioteca` | `#705-borrado-de-un-plano-de-la-biblioteca` |

Si alguno no coincide, **corrige el encabezado y no el enlace**: los enlaces de la tarea 1 son los
que ya han quedado escritos en `arquitectura-de-datos.md`.

- [ ] **Paso 5: Commit**

```bash
git add docs/logica-de-negocio.md
git commit -m "RN-30 y RN-40: propiedad, ciclo de vida, vinculación y valoración de planos"
```

---
## Tarea 3: Los casos de uso en `especificacion-funcional.md`

**Ficheros:**

- Modificar: `docs/especificacion-funcional.md:251-324` (toda la sección `## Planos`, hasta la línea
  anterior a `## No implementar`)

**Interfaces:**

- Consume: los identificadores `RN-30.1` a `RN-30.5`, `RN-40.1` a `RN-40.3` y `RN-70.5` de la tarea
  2, y sus *slugs*.
- Produce: los once encabezados `### CU-07` a `### CU-17`, cuyos *slugs* enlazó la tarea 2 desde la
  Trazabilidad de cada regla.

Hoy la sección `## Planos` tiene siete epígrafes **sin ID**, cuatro de ellos vacíos, uno duplicado y
ninguno con el formato de la `## Plantilla`. Esta tarea numera los cuatro ya redactados, redacta los
siete que faltan y deja los once con la misma estructura que CU-01 a CU-06.

El epígrafe `### Creación de un plano (Acceso a [Tu Biblioteca] + Acceso a interfaz de )`
—incompleto ya desde su propio título— **se elimina**: dice lo mismo que la creación de un plano y
su única aportación, que se entra al editor desde [Tu Biblioteca], pasa al flujo principal de CU-07.

- [ ] **Paso 1: Sustituir entera la sección `## Planos`**

Reemplaza desde `## Planos` hasta la línea anterior a `## No implementar` por los once casos de uso
siguientes.

````markdown
## Planos

### CU-07 Creación de un plano

**ID**: CU-07
**Nombre**: Creación de un plano
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario crea un plano nuevo y vacío. Se sigue la filosofía «ID First»: la fila se crea al entrar al editor, de forma que el autoguardado esté disponible desde el primer trazo aunque el usuario abandone la interfaz antes de lo esperado.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.

**Flujo principal**:

1. El usuario acciona el botón de crear un plano nuevo, desde [Tu Biblioteca] o desde el menú de navegación.
2. El sistema crea, en una única transacción, la fila del plano —contenido vacío, nombre por defecto, dimensiones de cuadrícula por defecto, `creation_date` y `update_date` al instante actual, `is_active` = FALSE e `is_published` = FALSE— y su referencia en [Tu Biblioteca] a nombre del usuario. Se aplica [RN-30.2](/docs/logica-de-negocio.md#302-ciclo-de-vida-de-un-plano).
3. El sistema devuelve al frontend el identificador del plano.
4. El sistema muestra la interfaz de edición con un plano vacío. A partir de este punto el autoguardado envía cada cambio contra ese identificador.
5. El usuario acciona el botón "Guardar".
6. El sistema actualiza el plano a `is_active` = TRUE.
7. El sistema muestra el mensaje "Plano guardado".

**Flujos alternativos**:

5a. El usuario abandona la interfaz de edición sin guardar.
6a. El plano queda con `is_active` = FALSE y lo elimina la purga diaria pasado un día, según [RN-30.3](/docs/logica-de-negocio.md#303-purga-de-borradores).

**Post-condiciones**:

- El plano queda registrado en el almacenamiento persistente y su relación con el usuario queda registrada en [Tu Biblioteca].
- El propietario del plano es el usuario que lo creó, y es el único que puede modificarlo, vincularlo o publicarlo. Se aplica [RN-30.1](/docs/logica-de-negocio.md#301-propiedad-y-edición-de-un-plano).
- El plano no es visible para ningún otro usuario mientras no se publique.

### CU-08 Edición de un plano propio

**ID**: CU-08
**Nombre**: Edición de un plano propio
**Actor principal**: Cliente (usuario autenticado y propietario del plano)
**Descripción**: El usuario modifica el contenido o los metadatos de un plano del que es propietario.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.
2. El usuario ha accedido a un plano guardado del que es propietario.

**Flujo principal**:

1. El usuario acciona la opción de editar el plano.
2. El sistema comprueba que el usuario es el propietario, según [RN-30.1](/docs/logica-de-negocio.md#301-propiedad-y-edición-de-un-plano).
3. El sistema muestra la interfaz de edición con el plano cargado.
4. El usuario modifica el contenido del plano, su nombre, su descripción o las dimensiones de la cuadrícula.
5. El sistema guarda los cambios y actualiza la fecha de última actualización.

**Flujos alternativos**:

2a. El usuario no es el propietario del plano.
3a. El sistema no ofrece la edición sino la copia, según [CU-09](#cu-09-fork-de-un-plano-de-terceros).

2b. El plano está anonimizado porque su propietario borró su cuenta.
3b. El sistema no ofrece la edición sino la copia, por el mismo motivo: un plano sin propietario no lo modifica nadie.

**Post-condiciones**:

- El plano queda actualizado en el almacenamiento persistente y en [Tu Biblioteca] del usuario.
- Si el plano estaba publicado, el cambio es inmediatamente visible para todos los usuarios que lo tengan importado y en el listado de los POIs a los que está vinculado. No hay copias que sincronizar: un plano es una única fila.

### CU-09 Fork de un plano de terceros

**ID**: CU-09
**Nombre**: Fork de un plano de terceros
**Actor principal**: Cliente (usuario autenticado, no propietario del plano)
**Descripción**: El usuario adapta a sus necesidades un plano importado de otro usuario. El sistema no modifica el original: crea una copia de la que el usuario pasa a ser propietario.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.
2. El usuario tiene en [Tu Biblioteca] un plano del que no es propietario.

**Flujo principal**:

1. El usuario acciona la opción de editar el plano ajeno.
2. El sistema muestra el mensaje "Este plano es de otro usuario. Al editarlo se creará una copia tuya y el original dejará de estar en tu biblioteca." con las opciones "Crear mi copia" y "Cancelar".
3. El usuario acciona "Crear mi copia".
4. El sistema crea, en una única transacción, un plano nuevo con el contenido, el nombre, la descripción y las dimensiones copiados del original, con el usuario como propietario, con la procedencia apuntando al plano original, `is_active` = TRUE e `is_published` = FALSE; y actualiza la referencia de [Tu Biblioteca] del usuario para que apunte a la copia. Se aplica [RN-30.4](/docs/logica-de-negocio.md#304-fork-de-un-plano-ajeno).
5. El sistema muestra la interfaz de edición con la copia cargada.

**Flujos alternativos**:

3a. El usuario acciona "Cancelar".
4a. El sistema aborta el proceso sin modificaciones y vuelve a la visualización del plano original.

**Post-condiciones**:

- Existe un plano nuevo cuyo propietario es el usuario, con la procedencia registrada.
- La copia no hereda las vinculaciones ni los votos del original: todavía no la ha valorado nadie.
- El plano original conserva intactos su propietario, sus vinculaciones y sus votos.
- El usuario deja de tener el original en [Tu Biblioteca] y pasa a tener su copia. Puede volver a importar el original más adelante, según [CU-12](#cu-12-importación-de-un-plano-a-tu-biblioteca).

### CU-10 Vinculación de un plano a un POI

**ID**: CU-10
**Nombre**: Vinculación de un plano a un POI
**Actor principal**: Cliente (usuario autenticado y propietario del plano)
**Descripción**: El usuario declara a qué punto de venta real corresponde un plano suyo, localizándolo en el mapa embebido de Google Maps o escribiendo su dirección.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.
2. El usuario es el propietario de un plano guardado.

**Flujo principal**:

1. El usuario acciona la opción de vincular el plano.
2. El sistema muestra un mapa embebido de Google Maps y un buscador.
3. El usuario localiza el punto de venta y lo selecciona.
4. El sistema comprueba si el punto de venta ya está registrado por su identificador de Google Maps.
5. El sistema registra el punto de venta si no existía, con su nombre, sus coordenadas y su dirección.
6. El sistema crea la vinculación entre el plano y el punto de venta. Se aplica [RN-40.1](/docs/logica-de-negocio.md#401-vinculación-de-un-plano-a-un-poi).
7. El sistema muestra el mensaje "Plano vinculado a <nombre del punto de venta>".

**Flujos alternativos**:

3a. El usuario no localiza el punto de venta en el mapa.
4a. El sistema le ofrece un formulario con los campos de la dirección por separado —nombre del sitio, calle, número, piso, localidad, provincia y código postal— y, opcionalmente, unas coordenadas aproximadas.
5a. El usuario rellena al menos el nombre del sitio y la dirección, y el flujo continúa en el paso 5.

6b. El plano ya estaba vinculado a ese punto de venta.
7b. El sistema rechaza la operación como conflicto y muestra el mensaje "Este plano ya está vinculado a ese punto de venta.".

**Post-condiciones**:

- Existe una vinculación entre el plano y el punto de venta, con cero votos.
- La vinculación no hace visible el plano: para eso hace falta publicarlo, según [CU-11](#cu-11-publicación-de-un-plano).
- Al desvincular, si era la última vinculación de un plano publicado, el plano deja de estar publicado en la misma transacción. Se aplica [RN-30.5](/docs/logica-de-negocio.md#305-requisito-de-publicación).

### CU-11 Publicación de un plano

**ID**: CU-11
**Nombre**: Publicación de un plano
**Actor principal**: Cliente (usuario autenticado y propietario del plano)
**Descripción**: El usuario sube al repositorio público un plano suyo para que otros usuarios puedan encontrarlo, verlo e importarlo.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.
2. El usuario es el propietario de un plano guardado.

**Flujo principal**:

1. El usuario acciona la opción de publicar el plano.
2. El sistema comprueba que el plano tiene al menos un punto de venta vinculado, según [RN-30.5](/docs/logica-de-negocio.md#305-requisito-de-publicación).
3. El sistema muestra el mensaje "Al publicar, este plano será visible para cualquier usuario en la ficha de los puntos de venta vinculados." con las opciones "Publicar" y "Cancelar".
4. El usuario acciona "Publicar".
5. El sistema marca el plano como publicado.
6. El sistema muestra el mensaje "Plano publicado".

**Flujos alternativos**:

2a. El plano no tiene ningún punto de venta vinculado.
3a. El sistema rechaza la publicación y muestra el mensaje "Antes de publicar, vincula el plano a al menos un punto de venta.", con acceso directo a [CU-10](#cu-10-vinculación-de-un-plano-a-un-poi).

4b. El usuario acciona "Cancelar".
5b. El sistema aborta el proceso sin modificaciones.

**Post-condiciones**:

- El plano aparece en el listado de todos los puntos de venta a los que está vinculado.
- El plano sigue siendo modificable únicamente por su propietario. Se aplica [RN-30.1](/docs/logica-de-negocio.md#301-propiedad-y-edición-de-un-plano).
- Los cambios posteriores del propietario son inmediatamente visibles para todos.

### CU-12 Importación de un plano a [Tu Biblioteca]

**ID**: CU-12
**Nombre**: Importación de un plano a [Tu Biblioteca]
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario guarda en [Tu Biblioteca] un plano publicado por otro usuario, para tenerlo a mano sin tener que buscarlo cada vez.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.
2. El usuario está viendo un plano publicado del que no es propietario.

**Flujo principal**:

1. El usuario acciona la opción de guardar el plano en [Tu Biblioteca].
2. El sistema crea la referencia entre el usuario y el plano, con la fecha de guardado al instante actual.
3. El sistema muestra el mensaje "Plano guardado en tu biblioteca".

**Flujos alternativos**:

2a. El usuario ya tenía el plano en [Tu Biblioteca].
3a. El sistema no crea nada y muestra el mensaje "Este plano ya está en tu biblioteca.".

**Post-condiciones**:

- El plano aparece en [Tu Biblioteca] del usuario, marcado como importado y no como propio.
- **No se duplica el plano**: se crea una referencia al plano del autor. Las correcciones posteriores del autor llegan a todos los que lo tengan importado.
- El usuario puede ver el plano, vincularle una lista de la compra y calcular rutas sobre él, pero no editarlo. Si intenta editarlo, se le ofrece la copia de [CU-09](#cu-09-fork-de-un-plano-de-terceros).

### CU-13 Borrado de un plano de [Tu Biblioteca]

**ID**: CU-13
**Nombre**: Borrado de un plano de [Tu Biblioteca]
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario quita un plano de [Tu Biblioteca]. El plano se elimina del sistema solo si nadie más puede llegar a él.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.
2. El usuario tiene el plano en [Tu Biblioteca].

**Flujo principal**:

1. El usuario acciona la opción de quitar el plano de su biblioteca.
2. El sistema muestra el mensaje "¿Quitar este plano de tu biblioteca?" con las opciones "Sí, quitarlo" y "Cancelar". La opción "Cancelar" es el botón predeterminado para la navegación por teclado.
3. El usuario acciona "Sí, quitarlo".
4. El sistema elimina la referencia entre el usuario y el plano. Se aplica [RN-70.5](/docs/logica-de-negocio.md#705-borrado-de-un-plano-de-la-biblioteca).
5. El sistema muestra el mensaje "Plano quitado de tu biblioteca".

**Flujos alternativos**:

2a. El usuario es el propietario del plano y el plano no está publicado.
3a. El sistema muestra el mensaje "Eres el autor de este plano y no está publicado: al quitarlo de tu biblioteca se eliminará del sistema. Esta acción es irreversible." con las opciones "Sí, eliminarlo" y "Cancelar".
4a. Si nadie más tiene el plano en su biblioteca, el sistema elimina físicamente el plano junto con sus vinculaciones y los votos de estas.

3b. El usuario acciona "Cancelar".
4b. El sistema aborta el proceso sin modificaciones.

**Post-condiciones**:

- El plano deja de aparecer en [Tu Biblioteca] del usuario.
- Si el plano era del usuario y estaba publicado, sobrevive con su propietario intacto: otros usuarios pueden tenerlo importado o llegar a él desde el listado de un punto de venta.
- Si el plano era de otro usuario, no se toca en absoluto.

### CU-14 Acceso a [Tu Biblioteca]

**ID**: CU-14
**Nombre**: Acceso a [Tu Biblioteca]
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario accede a la lista de los planos que tiene guardados, tanto propios como importados de terceros.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.

**Flujo principal**:

1. El usuario selecciona la opción de [Tu Biblioteca] en el menú de navegación.
2. El sistema recupera los planos guardados por el usuario, ordenados por fecha de guardado descendente.
3. El sistema muestra la lista con el nombre de cada plano, su fecha de última actualización, si es propio o importado y si está publicado.

**Flujos alternativos**:

2a. Si la sesión del usuario ha caducado mientras intentaba entrar, el sistema lo redirige al Login con el mensaje "Sesión expirada".

2b. El usuario no tiene ningún plano guardado.
3b. El sistema muestra un estado vacío con acceso directo a la creación de un plano, según [CU-07](#cu-07-creación-de-un-plano).

**Post-condiciones**:

- Se presenta al usuario la lista de sus planos con las acciones posibles sobre cada uno: visualización ([CU-15](#cu-15-acceso-y-visualización-de-un-plano)), edición ([CU-08](#cu-08-edición-de-un-plano-propio)) o copia ([CU-09](#cu-09-fork-de-un-plano-de-terceros)), vinculación ([CU-10](#cu-10-vinculación-de-un-plano-a-un-poi)), publicación ([CU-11](#cu-11-publicación-de-un-plano)) y borrado ([CU-13](#cu-13-borrado-de-un-plano-de-tu-biblioteca)).
- Los borradores sin guardar no aparecen en la lista.

### CU-15 Acceso y visualización de un plano

**ID**: CU-15
**Nombre**: Acceso y visualización de un plano
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario visualiza un plano al que tiene acceso, sea de [Tu Biblioteca] o el listado de un punto de venta.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.
2. El plano está en [Tu Biblioteca] del usuario o está publicado.

**Flujo principal**:

1. El usuario acciona el plano en la lista desde la que ha llegado a él.
2. El sistema recupera el plano, sus dimensiones de cuadrícula y el nombre de su autor.
3. El sistema muestra el plano dibujado sobre la cuadrícula de sus dimensiones.

**Flujos alternativos**:

2a. El plano ha dejado de existir mientras el usuario lo tenía en pantalla.
3a. El sistema muestra el mensaje "Este plano ya no está disponible." y devuelve al usuario a la lista de la que venía.

**Post-condiciones**:

- Se presenta al usuario una pantalla en la que puede visualizar el plano.
- Las acciones ofrecidas dependen de si el usuario es el propietario, según [RN-30.1](/docs/logica-de-negocio.md#301-propiedad-y-edición-de-un-plano).

### CU-16 Listado de planos de un POI

**ID**: CU-16
**Nombre**: Listado de planos de un POI
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario explora los planos que el sistema tiene registrados para un punto de venta concreto, ordenados por valoración.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.

**Flujo principal**:

1. El usuario localiza un punto de venta en el mapa embebido de Google Maps y lo selecciona.
2. El sistema recupera los planos publicados vinculados a ese punto de venta, ordenados por número de votos descendente.
3. El sistema muestra la lista con el nombre de cada plano, su número de votos y si el usuario ya lo ha votado.

**Flujos alternativos**:

2a. El punto de venta no tiene ningún plano publicado, o no está registrado en el sistema.
3a. El sistema muestra un estado vacío indicando que todavía no hay planos para ese punto de venta.

**Post-condiciones**:

- Se presenta al usuario la lista de planos disponibles para ese punto de venta, desde la que puede visualizarlos ([CU-15](#cu-15-acceso-y-visualización-de-un-plano)), importarlos ([CU-12](#cu-12-importación-de-un-plano-a-tu-biblioteca)) y valorarlos ([CU-17](#cu-17-upvote-y-retirada-de-upvote)).
- Solo aparecen los planos publicados. Se aplica [RN-30.2](/docs/logica-de-negocio.md#302-ciclo-de-vida-de-un-plano).

### CU-17 Upvote y retirada de upvote

**ID**: CU-17
**Nombre**: Upvote y retirada de upvote
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario valora lo preciso que es un plano para un punto de venta concreto, y puede retirar su valoración.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.
2. El usuario está viendo el listado de planos de un punto de venta o un plano llegado desde él.

**Flujo principal**:

1. El usuario acciona el botón de voto sobre un plano del listado.
2. El sistema comprueba que el usuario no es el propietario del plano, según [RN-40.3](/docs/logica-de-negocio.md#403-un-usuario-no-vota-su-propio-plano).
3. El sistema registra el voto e incrementa en uno el número de votos de esa vinculación, en la misma transacción. Se aplica [RN-40.2](/docs/logica-de-negocio.md#402-upvote-único-por-usuario-y-par).
4. El sistema muestra el botón en estado votado con el recuento actualizado.

**Flujos alternativos**:

1a. El usuario acciona el botón de voto sobre un plano que ya había votado.
2a. El sistema elimina el voto y decrementa en uno el número de votos de esa vinculación, en la misma transacción.
3a. El sistema muestra el botón en estado no votado con el recuento actualizado.

2b. El usuario es el propietario del plano.
3b. El sistema no ofrece el botón de voto sobre sus propios planos.

**Post-condiciones**:

- El voto queda registrado o retirado, y el número de votos de la vinculación refleja el número real de votos.
- El voto es por par plano-punto de venta y no por plano: el mismo plano puede estar votado por el usuario en un punto de venta y no en otro.
- Si el usuario borra su cuenta, sus votos se eliminan y los recuentos bajan en consecuencia. Se aplica [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta).
````

- [ ] **Paso 2: Ampliar las post-condiciones de CU-05 con lo que ahora sabemos de los planos**

En `### CU-05 Borrado de cuenta`, sustituye la post-condición que hoy dice:

```markdown
- Los planos creados por el usuario quedan anonimizados, no eliminados: pierden la referencia a su propietario y siguen disponibles para los usuarios que los tuvieran importados en su biblioteca. Nadie puede volver a modificarlos.
```

por:

```markdown
- Los planos creados por el usuario quedan anonimizados, no eliminados: pierden la referencia a su propietario y su descripción, y siguen disponibles para los usuarios que los tuvieran importados en su biblioteca. Nadie puede volver a modificarlos, vincularlos ni publicarlos. Se aplica [RN-30.1](/docs/logica-de-negocio.md#301-propiedad-y-edición-de-un-plano).
- Se exceptúan de la anonimización, y se eliminan físicamente, los borradores del usuario y sus planos no publicados que ningún otro usuario tenga en su biblioteca: sin propietario no aparecerían en ninguna consulta del sistema, así que anonimizarlos solo dejaría filas invisibles. Se aplica [RN-70.1](/docs/logica-de-negocio.md#701-anonimización-como-mínimo-exigible).
- Los votos del usuario se eliminan y el número de votos de las vinculaciones afectadas baja en consecuencia. Se aplica [RN-40.2](/docs/logica-de-negocio.md#402-upvote-único-por-usuario-y-par).
```

Corrige de paso, **solo en las post-condiciones que toques**, los enlaces que apuntan a
`/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos` para que apunten a la regla
concreta: `#702-borrado-de-cuenta` y `#703-desactivación-de-una-lista-de-la-compra`.

- [ ] **Paso 3: Comprobar la numeración, los epígrafes vacíos y la trazabilidad en los dos sentidos**

```bash
grep -n "^### CU-" docs/especificacion-funcional.md
grep -n "Edición de un plano de terceros\|Guardado de un plano a\|Subida de un plano al repositorio\|Acceso a interfaz de" docs/especificacion-funcional.md
grep -rn "/Documentacion/" docs/especificacion-funcional.md
```

Esperado del primero: `CU-01` a `CU-17`, sin saltos ni repeticiones. Del segundo y del tercero:
**sin resultados** — los cuatro epígrafes vacíos han desaparecido y no queda ningún enlace a la ruta
vieja.

Comprueba después la trazabilidad en los dos sentidos:

```bash
grep -n "CU-0[789]\|CU-1[0-7]" docs/logica-de-negocio.md
```

Cada `CU` que un caso de uso invoca tiene que aparecer en la Trazabilidad de esa `RN`, y cada `RN`
que una Trazabilidad nombra tiene que estar enlazada desde el caso de uso. La correspondencia
esperada es:

| Regla | Casos de uso en su Trazabilidad |
|---|---|
| RN-30.1 | CU-08, CU-10, CU-11 |
| RN-30.2 | CU-07, CU-11, CU-16 |
| RN-30.3 | ninguno (proceso periódico); menciona CU-07 como origen |
| RN-30.4 | CU-09 |
| RN-30.5 | CU-11, CU-10 |
| RN-40.1 | CU-10 |
| RN-40.2 | CU-17, CU-05 |
| RN-40.3 | CU-17 |
| RN-70.5 | CU-13, CU-05 |

- [ ] **Paso 4: Commit**

```bash
git add docs/especificacion-funcional.md
git commit -m "CU-07 a CU-17: casos de uso de planos, biblioteca, vinculación y valoración"
```

---

## Tarea 4: Cerrar el `PENDIENTE` de `diseño-tfg.md`

**Ficheros:**

- Modificar: `docs/diseño-tfg.md:151-152` (la funcionalidad `Borrado de un plano`)
- Modificar: `docs/diseño-tfg.md`, sección `#### Estructura DTO {#planos-estructura}`

**Interfaces:**

- Consume: `RN-70.5` de la tarea 2 y la decisión de las dimensiones de cuadrícula de la tarea 1.
- Produce: nada que consuman las tareas siguientes. Es la última tarea de documentación.

- [ ] **Paso 1: Resolver el `PENDIENTE` sobre el borrado de un plano**

Sustituye estas dos líneas:

```markdown
`Borrado de un plano`: borrar un plano de la biblioteca de planos del usuario.
  PENDIENTE: GESTION DE UN PLANO BORRADO POR EL USUARIO - SE ELIMINA DEL SISTEMA?
```

por:

```markdown
`Borrado de un plano`: borrar un plano de la biblioteca de planos del usuario. Siempre se elimina
  la referencia del usuario al plano. El plano en sí solo se elimina del sistema si quien lo borra
  es su autor, el plano no está publicado y ningún otro usuario lo tiene en su biblioteca; si está
  publicado, sobrevive, porque otros usuarios pueden tenerlo importado o llegar a él desde la ficha
  de un punto de venta. Ver
  [RN-70.5](/docs/logica-de-negocio.md#705-borrado-de-un-plano-de-la-biblioteca).
```

- [ ] **Paso 2: Dejar dicho en `#planos-estructura` que las dimensiones no van en el JSON**

Al final de la subsección `#### Estructura DTO {#planos-estructura}`, después de la lista de
atributos del objeto JSON y del ejemplo, añade:

```markdown
Las dimensiones de la cuadrícula —número de columnas y de filas— **no forman parte de este JSON**.
Van en columnas propias de la tabla `layouts`, porque son metadatos del lienzo y no elementos del
plano, y porque deducirlas del `max(posx + width)` del contenido borraría las franjas vacías que el
autor haya dejado a propósito a la derecha o abajo. Ver
[arquitectura-de-datos.md](/docs/arquitectura-de-datos.md#planos-de-distribución).
```

- [ ] **Paso 3: Comprobar que no queda ningún `PENDIENTE` de planos**

```bash
grep -n "PENDIENTE" docs/diseño-tfg.md
grep -rn "/Documentacion/" docs/diseño-tfg.md
```

Esperado: ambos **sin resultados**. Si aparece algún `PENDIENTE` que no sea el de los planos,
déjalo: EC-80.4 prohíbe tocar lo ajeno al cambio en curso.

- [ ] **Paso 4: Commit**

```bash
git add docs/diseño-tfg.md
git commit -m "RN-70.5 cierra el PENDIENTE del borrado de un plano"
```

---
## Tarea 5: Entidades de dominio y configuración de EF Core

**Ficheros:**

- Crear: `Backend/src/Tfg.Domain/Layouts/Layout.cs`
- Crear: `Backend/src/Tfg.Domain/Layouts/UserLayout.cs`
- Crear: `Backend/src/Tfg.Domain/Layouts/PoiLayout.cs`
- Crear: `Backend/src/Tfg.Domain/Layouts/Upvote.cs`
- Crear: `Backend/src/Tfg.Domain/PointsOfSale/Poi.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/LayoutConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/UserLayoutConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/PoiConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/PoiLayoutConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/UpvoteConfiguration.cs`
- Modificar: `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs`
- Test: ninguno, y es deliberado. Ver «Cómo se verifica este plan».

**Interfaces:**

- Consume: los nombres de tabla, columna y constraint de la tarea 1, y los identificadores de regla
  de la tarea 2, que los comentarios citan por EC-30.4.
- Produce: los tipos `Tfg.Domain.Layouts.Layout`, `Tfg.Domain.Layouts.UserLayout`,
  `Tfg.Domain.Layouts.PoiLayout`, `Tfg.Domain.Layouts.Upvote` y `Tfg.Domain.PointsOfSale.Poi`, con
  las propiedades exactas que se listan abajo; y los `DbSet` `Layouts`, `UserLayouts`, `Pois`,
  `PoiLayouts` y `Upvotes` de `AppDbContext`, que la tarea 6 convierte en migración.

**Un detalle que hay que conocer antes de escribir la primera línea.** En C# un miembro no puede
llamarse igual que el tipo que lo contiene: `public string Layout` dentro de `class Layout` es el
error de compilación CS0542. Por eso la propiedad del JSON se llama `LayoutJson` y su configuración
lleva `.HasColumnName("layout")`. Es la **única** excepción legítima a EC-20.12 —«nunca se escribe a
mano un `HasColumnName` salvo cuando el nombre de la propiedad y el de la columna difieren de
verdad»— en todo el esquema, y aquí difieren de verdad.

- [ ] **Paso 1: Crear la entidad `Layout`**

```csharp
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
```

- [ ] **Paso 2: Crear la entidad `UserLayout`**

```csharp
namespace Tfg.Domain.Layouts;

/// <summary>
/// Referencia de [Tu Biblioteca]: un plano que un usuario tiene guardado, propio
/// o importado de un tercero. Se corresponde con la tabla <c>user_layouts</c>.
/// </summary>
/// <remarks>
/// El propietario tiene siempre una fila aquí, insertada en la misma transacción
/// que el plano durante el patrón «ID First». Así la biblioteca es una única
/// consulta sobre esta tabla y no una unión con <c>layouts.owner_id</c>, que
/// dejaría de encontrar los planos propios en cuanto la cuenta se anonimizase.
/// </remarks>
public class UserLayout
{
    /// <summary>Usuario que tiene el plano guardado.</summary>
    public int UserId { get; set; }

    /// <summary>Plano guardado.</summary>
    public int LayoutId { get; set; }

    /// <summary>Momento en que se guardó; ordena la biblioteca.</summary>
    public DateTimeOffset SavedAt { get; set; }
}
```

- [ ] **Paso 3: Crear la entidad `PoiLayout`**

```csharp
namespace Tfg.Domain.Layouts;

/// <summary>
/// Vinculación entre un plano y el punto de venta que esquematiza. Se corresponde
/// con la tabla <c>poi_layouts</c>.
/// </summary>
/// <remarks>
/// RN-40.1: la vinculación la crea y la deshace solo el propietario del plano. Es
/// lo que se vota, y no el plano suelto: un mismo plano puede ser preciso para un
/// local y no para otro.
/// </remarks>
public class PoiLayout
{
    /// <summary>Identificador único autogenerado (<c>poi_layout_id</c>).</summary>
    public int PoiLayoutId { get; set; }

    /// <summary>Plano vinculado.</summary>
    public int LayoutId { get; set; }

    /// <summary>Punto de venta al que se vincula.</summary>
    public int PoiId { get; set; }

    /// <summary>
    /// RN-40.2: número de votos de esta vinculación. Contador desnormalizado que
    /// mantiene <c>Tfg.Application</c> en la misma transacción que el voto, nunca
    /// un <i>trigger</i>. Un CHECK impide que baje de cero.
    /// </summary>
    public int NumUpvotes { get; set; }

    /// <summary>Momento en que se creó la vinculación.</summary>
    public DateTimeOffset LinkedAt { get; set; }
}
```

- [ ] **Paso 4: Crear la entidad `Upvote`**

```csharp
namespace Tfg.Domain.Layouts;

/// <summary>
/// Voto de un usuario a una vinculación plano-POI. Se corresponde con la tabla
/// <c>upvotes</c>.
/// </summary>
/// <remarks>
/// RN-70.2: el voto se elimina con la cuenta y no se anonimiza, porque es una
/// opinión atribuida a una persona. Sin autor no se podría garantizar que una
/// vinculación no acumule votos de la misma cuenta.
/// </remarks>
public class Upvote
{
    /// <summary>Usuario que emite el voto.</summary>
    public int UserId { get; set; }

    /// <summary>Vinculación plano-POI votada.</summary>
    public int PoiLayoutId { get; set; }

    /// <summary>Momento del voto.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
```

- [ ] **Paso 5: Crear la entidad `Poi`**

```csharp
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

    /// <summary>Nombre del sitio, por ejemplo «Gadis Alfonso Molina».</summary>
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
```

- [ ] **Paso 6: Crear `LayoutConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Layouts;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Layout"/> con la tabla <c>layouts</c>.
/// </summary>
public class LayoutConfiguration : IEntityTypeConfiguration<Layout>
{
    public void Configure(EntityTypeBuilder<Layout> builder)
    {
        builder.ToTable("layouts", t =>
        {
            t.HasCheckConstraint("ck_layouts_grid_cols_positive", "grid_cols > 0");
            t.HasCheckConstraint("ck_layouts_grid_rows_positive", "grid_rows > 0");
        });

        builder.HasKey(l => l.LayoutId);

        builder.Property(l => l.Name)
            .HasMaxLength(100)
            .HasDefaultValue("Plano sin título")
            .IsRequired();

        builder.Property(l => l.Description).HasMaxLength(500);

        // Única excepción de EC-20.12 en el esquema, y difieren de verdad: en C#
        // un miembro no puede llamarse igual que su tipo contenedor (CS0542), así
        // que la propiedad es LayoutJson y la columna sigue siendo `layout`.
        // El DEFAULT protege las inserciones en SQL crudo, que no pasan por EF
        // Core, y sostiene el patrón «ID First»: la fila nace con el plano vacío.
        builder.Property(l => l.LayoutJson)
            .HasColumnName("layout")
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'[]'::jsonb")
            .IsRequired();

        builder.Property(l => l.GridCols)
            .IsRequired()
            .HasDefaultValue((short)12);

        builder.Property(l => l.GridRows)
            .IsRequired()
            .HasDefaultValue((short)12);

        builder.Property(l => l.CreationDate).IsRequired();
        builder.Property(l => l.UpdateDate).IsRequired();

        builder.Property(l => l.IsActive)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(l => l.IsPublished)
            .IsRequired()
            .HasDefaultValue(false);

        // RN-70.2: al borrarse la cuenta el plano se anonimiza, no se elimina.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(l => l.OwnerId)
            .OnDelete(DeleteBehavior.SetNull);

        // RN-30.4: borrar el original ni se impide ni arrastra a sus copias, que
        // son planos independientes con su propio autor.
        builder.HasOne<Layout>()
            .WithMany()
            .HasForeignKey(l => l.ForkedFromLayoutId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(l => l.OwnerId);

        // RN-30.3: la purga busca exactamente esta fila. Parcial, para dejar fuera
        // del índice todos los planos vivos, que son la inmensa mayoría.
        builder.HasIndex(l => l.CreationDate)
            .HasDatabaseName("ix_layouts_creation_date_inactive")
            .HasFilter("NOT is_active");
    }
}
```

- [ ] **Paso 7: Crear `UserLayoutConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Layouts;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="UserLayout"/> con la tabla <c>user_layouts</c>.
/// </summary>
public class UserLayoutConfiguration : IEntityTypeConfiguration<UserLayout>
{
    public void Configure(EntityTypeBuilder<UserLayout> builder)
    {
        builder.ToTable("user_layouts");

        // El prefijo user_id sirve la consulta de [Tu Biblioteca] sin índice extra.
        builder.HasKey(ul => new { ul.UserId, ul.LayoutId });

        builder.Property(ul => ul.SavedAt).IsRequired();

        // RN-70.2: la referencia de biblioteca es dato personal sin uso
        // estadístico, así que se elimina con la cuenta.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(ul => ul.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Sin plano no hay nada a lo que referirse.
        builder.HasOne<Layout>()
            .WithMany()
            .HasForeignKey(ul => ul.LayoutId)
            .OnDelete(DeleteBehavior.Cascade);

        // RN-70.5: «qué usuarios tienen importado este plano» es la pregunta que
        // decide si un plano se borra o sobrevive.
        builder.HasIndex(ul => ul.LayoutId);
    }
}
```

- [ ] **Paso 8: Crear `PoiConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.PointsOfSale;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Poi"/> con la tabla <c>pois</c>.
/// </summary>
public class PoiConfiguration : IEntityTypeConfiguration<Poi>
{
    public void Configure(EntityTypeBuilder<Poi> builder)
    {
        builder.ToTable("pois", t =>
        {
            // «Se prevendrá que haya entradas vacías»: si el usuario no localiza
            // el sitio en el mapa, tiene que escribir la dirección a mano.
            t.HasCheckConstraint(
                "ck_pois_place_id_or_address",
                "place_id IS NOT NULL OR full_address IS NOT NULL");

            // Media coordenada no es una coordenada.
            t.HasCheckConstraint(
                "ck_pois_coordinates_complete",
                "(latitude IS NULL) = (longitude IS NULL)");

            t.HasCheckConstraint(
                "ck_pois_latitude_range",
                "latitude IS NULL OR (latitude BETWEEN -90 AND 90)");

            t.HasCheckConstraint(
                "ck_pois_longitude_range",
                "longitude IS NULL OR (longitude BETWEEN -180 AND 180)");
        });

        builder.HasKey(p => p.PoiId);

        builder.Property(p => p.PlaceId).HasMaxLength(100);

        builder.Property(p => p.DisplayName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.FullAddress).HasMaxLength(200);
        builder.Property(p => p.StreetName).HasMaxLength(150);
        builder.Property(p => p.StreetNumber).HasMaxLength(20);
        builder.Property(p => p.Apartment).HasMaxLength(20);
        builder.Property(p => p.CityLocality).HasMaxLength(100);
        builder.Property(p => p.StateProvince).HasMaxLength(100);

        // char(5): cinco dígitos con los ceros a la izquierda significativos.
        builder.Property(p => p.PostalCode)
            .HasMaxLength(5)
            .IsFixedLength();

        // SET NULL: el local sigue existiendo aunque se retire la cadena del
        // scraping.
        builder.HasOne<Site>()
            .WithMany()
            .HasForeignKey(p => p.SiteId)
            .OnDelete(DeleteBehavior.SetNull);

        // En PostgreSQL un índice UNIQUE admite varios NULL, así que los POIs
        // personalizados conviven sin chocar entre sí y no hace falta filtrarlo.
        builder.HasIndex(p => p.PlaceId).IsUnique();

        builder.HasIndex(p => p.SiteId);
    }
}
```

- [ ] **Paso 9: Crear `PoiLayoutConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Layouts;
using Tfg.Domain.PointsOfSale;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="PoiLayout"/> con la tabla <c>poi_layouts</c>.
/// </summary>
public class PoiLayoutConfiguration : IEntityTypeConfiguration<PoiLayout>
{
    public void Configure(EntityTypeBuilder<PoiLayout> builder)
    {
        // RN-40.2: convierte en error inmediato lo que sería una deriva
        // silenciosa del contador.
        builder.ToTable("poi_layouts", t => t.HasCheckConstraint(
            "ck_poi_layouts_num_upvotes_non_negative",
            "num_upvotes >= 0"));

        builder.HasKey(pl => pl.PoiLayoutId);

        builder.Property(pl => pl.NumUpvotes)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(pl => pl.LinkedAt).IsRequired();

        // La vinculación no significa nada sin sus dos extremos.
        builder.HasOne<Layout>()
            .WithMany()
            .HasForeignKey(pl => pl.LayoutId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Poi>()
            .WithMany()
            .HasForeignKey(pl => pl.PoiId)
            .OnDelete(DeleteBehavior.Cascade);

        // RN-40.1: un par plano-POI se vincula una sola vez. Su prefijo layout_id
        // sirve además el sentido inverso y la comprobación de RN-30.5, así que
        // no hace falta un índice aparte sobre esa columna.
        builder.HasIndex(pl => new { pl.LayoutId, pl.PoiId }).IsUnique();

        // La consulta principal del subsistema: los planos de un POI ordenados por
        // valoración. El índice la sirve entera, sin ordenación en memoria.
        builder.HasIndex(pl => new { pl.PoiId, pl.NumUpvotes })
            .IsDescending(false, true);
    }
}
```

- [ ] **Paso 10: Crear `UpvoteConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Layouts;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Upvote"/> con la tabla <c>upvotes</c>.
/// </summary>
public class UpvoteConfiguration : IEntityTypeConfiguration<Upvote>
{
    public void Configure(EntityTypeBuilder<Upvote> builder)
    {
        builder.ToTable("upvotes");

        // RN-40.2: la PK compuesta es lo que garantiza un voto por usuario y par.
        // El orden pone user_id de prefijo, que es lo que necesitan «todos los
        // votos de un usuario» y el decremento en bloque del borrado de cuenta.
        builder.HasKey(u => new { u.UserId, u.PoiLayoutId });

        builder.Property(u => u.CreatedAt).IsRequired();

        // RN-70.2: el voto es una opinión atribuida a una persona y se elimina con
        // la cuenta. El manejador los borra explícitamente antes que al usuario,
        // para poder decrementar los contadores; este CASCADE es la red de
        // seguridad que no debería llegar a dispararse.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(u => u.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Sin vinculación no hay nada que valorar.
        builder.HasOne<PoiLayout>()
            .WithMany()
            .HasForeignKey(u => u.PoiLayoutId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(u => u.PoiLayoutId);
    }
}
```

- [ ] **Paso 11: Añadir los cinco `DbSet` a `AppDbContext`**

En `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs`, añade los `using`:

```csharp
using Tfg.Domain.Layouts;
```

y, después de `public DbSet<ShoppingListItem> ShoppingListItems => Set<ShoppingListItem>();`, los
cinco `DbSet`:

```csharp
    /// <summary>Tabla <c>layouts</c>: los planos de distribución.</summary>
    public DbSet<Layout> Layouts => Set<Layout>();

    /// <summary>Tabla <c>user_layouts</c>: los planos de [Tu Biblioteca].</summary>
    public DbSet<UserLayout> UserLayouts => Set<UserLayout>();

    /// <summary>Tabla <c>pois</c>: los locales físicos con plano vinculable.</summary>
    public DbSet<Poi> Pois => Set<Poi>();

    /// <summary>Tabla <c>poi_layouts</c>: las vinculaciones plano-POI (RN-40.1).</summary>
    public DbSet<PoiLayout> PoiLayouts => Set<PoiLayout>();

    /// <summary>Tabla <c>upvotes</c>: los votos a una vinculación (RN-40.2).</summary>
    public DbSet<Upvote> Upvotes => Set<Upvote>();
```

`Tfg.Domain.PointsOfSale` ya está importado en el fichero, así que `Poi` no necesita `using` nuevo.

**`IAppDbContext` no se toca.** Sigue exponiendo solo `Users`, según el criterio ya establecido en
los dos planes de datos anteriores: un `DbSet` sube al puerto cuando un manejador lo necesita, y
aquí todavía no hay manejadores. Publicarlo ahora sería una abstracción sin uso (EC-10.2).

- [ ] **Paso 12: Compilar**

Run: `dotnet build tfgapp.sln`
Expected: `Build succeeded`, **0 avisos y 0 errores** en los siete proyectos.
`TreatWarningsAsErrors` está activo, así que un CS1591 —miembro público sin comentario XML— es un
error de compilación, no un aviso.

- [ ] **Paso 13: Comprobar que el dominio sigue sin saber que EF Core existe**

Run: `grep -rn "EntityFrameworkCore" Backend/src/Tfg.Domain --include=*.cs`
Expected: **sin resultados**. Si aparece algo, EC-40.1 se ha roto y hay que deshacerlo antes de
seguir.

- [ ] **Paso 14: Commit**

```bash
git add Backend/src/Tfg.Domain/Layouts Backend/src/Tfg.Domain/PointsOfSale \
        Backend/src/Tfg.Infrastructure/Persistence
git commit -m "Entidades y configuración de planos, POIs, biblioteca y valoraciones"
```

---
## Tarea 6: Generar, revisar y aplicar la migración `AddLayouts`

**Ficheros:**

- Crear (generado): `Backend/src/Tfg.Infrastructure/Persistence/Migrations/*_AddLayouts.cs`
- Crear (generado): `Backend/src/Tfg.Infrastructure/Persistence/Migrations/*_AddLayouts.Designer.cs`
- Modificar (generado): `Backend/src/Tfg.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs`

**Interfaces:**

- Consume: los cinco `DbSet` y las cinco configuraciones de la tarea 5.
- Produce: las cinco tablas en PostgreSQL, sobre las que opera el script de la tarea 7.

**La migración no se escribe a mano.** Se genera, se lee y, si el SQL no coincide con el diseño, se
corrige la configuración de la tarea 5 y se vuelve a generar.

- [ ] **Paso 1: Generar la migración**

```bash
dotnet tool restore
dotnet ef migrations add AddLayouts -o Persistence/Migrations \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

`-o Persistence/Migrations` es **obligatorio**: sin él `dotnet ef` genera en `Migrations/` y el build
falla, porque `.editorconfig` exime de IDE0005 e IDE0161 solo a
`Backend/src/Tfg.Infrastructure/Persistence/Migrations/*.cs`. `-s` también lo es: sin él no se leen
los *user-secrets* y falla con «Falta la cadena de conexión».

El nombre va en inglés y `PascalCase`, con el verbo delante: es un identificador y le aplica EC-10.3.

- [ ] **Paso 2: Leer el SQL antes de aplicarlo**

```bash
dotnet ef migrations script --idempotent \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

Comprueba estos once puntos sobre el SQL generado. Si alguno falla, corrige la configuración de la
tarea 5, ejecuta `dotnet ef migrations remove -p Backend/src/Tfg.Infrastructure -s
Backend/src/Tfg.Api` y vuelve al paso 1.

1. Se crean cinco tablas: `layouts`, `user_layouts`, `pois`, `poi_layouts` y `upvotes`. Todos los
   nombres de tabla y de columna en `snake_case`, sin un solo `HasColumnName` a mano salvo el de
   `layout`.
2. `layouts.layout` es `jsonb NOT NULL DEFAULT '[]'::jsonb`, y la columna se llama `layout`, no
   `layout_json`.
3. `layouts.name` es `character varying(100) NOT NULL DEFAULT 'Plano sin título'`, y
   `layouts.grid_cols` y `grid_rows` son `smallint NOT NULL DEFAULT 12`.
4. `layouts` lleva los dos CHECK `ck_layouts_grid_cols_positive` y `ck_layouts_grid_rows_positive`.
5. `layouts.owner_id` y `layouts.forked_from_layout_id` son FK `ON DELETE SET NULL`, la segunda
   contra la propia `layouts`.
6. El índice de la purga es **parcial**: `CREATE INDEX ix_layouts_creation_date_inactive ON layouts
   (creation_date) WHERE NOT is_active`.
7. `pois.postal_code` es `character(5)` —no `varchar`, no `smallint`— y `pois.street_number` es
   `character varying(20)`.
8. `pois` lleva los cuatro CHECK: `ck_pois_place_id_or_address`, `ck_pois_coordinates_complete`,
   `ck_pois_latitude_range` y `ck_pois_longitude_range`; y el índice UNIQUE sobre `place_id`, **sin**
   cláusula `WHERE`.
9. `poi_layouts` lleva `UNIQUE (layout_id, poi_id)`, el CHECK
   `ck_poi_layouts_num_upvotes_non_negative`, y el índice `(poi_id, num_upvotes DESC)` con el `DESC`
   explícito en la segunda columna.
10. `user_layouts` y `upvotes` tienen PK compuesta en el orden `(user_id, layout_id)` y
    `(user_id, poi_layout_id)` respectivamente, y sus cuatro FK son `ON DELETE CASCADE`.
11. No aparece ningún `CREATE EXTENSION` nuevo: este plan no añade extensiones. En particular, **no
    hay PostGIS**.

Un detalle que ya se anotó en el plan de sesiones y que volverá a aparecer: las claves primarias
salen como `integer GENERATED BY DEFAULT AS IDENTITY` y no como `serial`. Es la misma semántica con
la sintaxis moderna del estándar, y coincide con `users.user_id`; la palabra «serial» del documento
de arquitectura de datos es convención de escritura y no un tipo literal.

Otro detalle esperable: EF Core no genera índice para las claves ajenas cuyas columnas ya son el
prefijo de un índice existente. Por eso **no** habrá un `ix_poi_layouts_layout_id` —lo cubre el
UNIQUE `(layout_id, poi_id)`— ni un `ix_poi_layouts_poi_id` —lo cubre `(poi_id, num_upvotes DESC)`—.
Sí habrá `ix_layouts_forked_from_layout_id`, que el plan no enumeraba pero es útil: sostiene la
comprobación del `SET NULL` al borrar un plano del que otros son copia.

- [ ] **Paso 3: Aplicar la migración**

```bash
dotnet ef database update -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

Expected: termina en `Done.`

- [ ] **Paso 4: Comprobar el esquema aplicado con `psql`**

```bash
psql -h localhost -U tfg_app -d tfg -w -c "\d layouts"
psql -h localhost -U tfg_app -d tfg -w -c "\d pois"
psql -h localhost -U tfg_app -d tfg -w -c "\d poi_layouts"
psql -h localhost -U tfg_app -d tfg -w -c "\d user_layouts"
psql -h localhost -U tfg_app -d tfg -w -c "\d upvotes"
psql -h localhost -U tfg_app -d tfg -w -c "SELECT migration_id FROM \"__EFMigrationsHistory\";"
```

Expected: las cinco tablas conformes al diseño, y `AddLayouts` como última fila del historial. Las
columnas de `__EFMigrationsHistory` están en `snake_case` por `EFCore.NamingConventions`, pero el
nombre de la tabla se mantiene entrecomillado en `PascalCase`.

- [ ] **Paso 5: Commit**

```bash
git add Backend/src/Tfg.Infrastructure/Persistence/Migrations
git commit -m "Migración AddLayouts: planos, POIs, biblioteca y valoraciones"
```

---

## Tarea 7: Verificar el esquema contra PostgreSQL y registrar la verificación

**Ficheros:**

- Crear: `Backend/scripts/verificacion-planos.sql`
- Modificar: `docs/registro-de-verificacion.md`
- Modificar: `CLAUDE.md` (el párrafo «Estado (agosto 2026)»)

**Interfaces:**

- Consume: las cinco tablas creadas por la tarea 6.
- Produce: nada. Es la última tarea del plan.

**Ojo con la ruta.** La especificación de diseño escribe `scripts/verificacion-planos.sql`, pero los
dos scripts que ya existen viven en `Backend/scripts/`. El fichero nuevo va **con ellos**, en
`Backend/scripts/verificacion-planos.sql`.

- [ ] **Paso 1: Escribir el script de verificación**

Crea `Backend/scripts/verificacion-planos.sql` con este contenido:

```sql
-- Verificación del esquema de planos, POIs, biblioteca y valoraciones.
-- Comprueba los UNIQUE, los CHECK, los borrados en cascada y el índice de
-- valoración contra datos de prueba. No deja rastro: termina en ROLLBACK.
--
-- Uso: psql -h localhost -U tfg_app -d tfg -w -f Backend/scripts/verificacion-planos.sql
--
-- OJO: los bloques 1, 2, 3, 5 y 6 esperan un error. Ejecutar SIN ON_ERROR_STOP.

BEGIN;

-- Dos usuarios: el autor de los planos y quien los importa y los vota.
CREATE TEMP TABLE fixture AS
WITH autor AS (
    INSERT INTO users (email, username, password_hash, is_verified)
    VALUES ('planos.autor@example.com', 'verificacion_autor',
            '$argon2id$v=19$m=19456,t=2,p=1$c2FsdGVkc2FsdGVk$aGFzaGVkaGFzaGVk', TRUE)
    RETURNING user_id
), lector AS (
    INSERT INTO users (email, username, password_hash, is_verified)
    VALUES ('planos.lector@example.com', 'verificacion_lector',
            '$argon2id$v=19$m=19456,t=2,p=1$c2FsdGVkc2FsdGVk$aGFzaGVkaGFzaGVk', TRUE)
    RETURNING user_id
), sitio AS (
    INSERT INTO sites (name, brand, catalog_url)
    VALUES ('Gadis en línea (planos)', 'GadisPlanos',
            'https://ejemplo.test/gadis-planos')
    RETURNING site_id
)
SELECT (SELECT user_id FROM autor)  AS autor,
       (SELECT user_id FROM lector) AS lector,
       (SELECT site_id FROM sitio)  AS sitio;

-- Un POI de Google Maps y un POI personalizado, sin place_id.
INSERT INTO pois (place_id, display_name, site_id, latitude, longitude,
                  full_address, city_locality, state_province, postal_code)
SELECT 'ChIJVerificacionPlanos001', 'Gadis Alfonso Molina', sitio,
       43.3402, -8.4012, 'Av. de Alfonso Molina, s/n, A Coruña',
       'A Coruña', 'A Coruña', '15006'
FROM fixture;

INSERT INTO pois (display_name, full_address, street_name, street_number,
                  city_locality, state_province, postal_code)
VALUES ('Tienda del barrio', 'Rúa Falsa 12-14, Vitoria-Gasteiz',
        'Rúa Falsa', '12-14', 'Vitoria-Gasteiz', 'Araba/Álava', '01001');

-- Dos planos del autor: uno publicado y un borrador que nunca se guardó.
INSERT INTO layouts (owner_id, name, description, layout, grid_cols, grid_rows,
                     creation_date, update_date, is_active, is_published)
SELECT autor, 'Gadis Alfonso Molina — planta baja', 'Escrito por el autor',
       '[{"id":1,"posx":0,"posy":0,"width":1,"height":1}]'::jsonb, 12, 8,
       now(), now(), TRUE, TRUE
FROM fixture;

INSERT INTO layouts (owner_id, creation_date, update_date)
SELECT autor, now() - INTERVAL '2 days', now() - INTERVAL '2 days' FROM fixture;

CREATE TEMP TABLE ids AS
SELECT (SELECT layout_id FROM layouts WHERE is_published) AS publicado,
       (SELECT layout_id FROM layouts WHERE NOT is_active) AS borrador,
       (SELECT poi_id FROM pois WHERE place_id IS NOT NULL) AS poi_maps,
       (SELECT poi_id FROM pois WHERE place_id IS NULL)     AS poi_propio;

-- El autor tiene su plano en la biblioteca desde que lo creó; el lector lo importa.
INSERT INTO user_layouts (user_id, layout_id, saved_at)
SELECT f.autor, i.publicado, now() FROM fixture f, ids i;
INSERT INTO user_layouts (user_id, layout_id, saved_at)
SELECT f.autor, i.borrador, now() FROM fixture f, ids i;
INSERT INTO user_layouts (user_id, layout_id, saved_at)
SELECT f.lector, i.publicado, now() FROM fixture f, ids i;

-- El plano publicado se vincula a los dos POIs.
INSERT INTO poi_layouts (layout_id, poi_id, linked_at)
SELECT publicado, poi_maps, now() FROM ids;
INSERT INTO poi_layouts (layout_id, poi_id, linked_at)
SELECT publicado, poi_propio, now() FROM ids;

-- El lector vota la vinculación al POI de Maps. RN-40.2: contador en la misma
-- transacción que el voto.
INSERT INTO upvotes (user_id, poi_layout_id, created_at)
SELECT f.lector, pl.poi_layout_id, now()
FROM fixture f, ids i
JOIN poi_layouts pl ON pl.layout_id = i.publicado AND pl.poi_id = i.poi_maps;

UPDATE poi_layouts SET num_upvotes = num_upvotes + 1
WHERE poi_layout_id = (SELECT pl.poi_layout_id FROM ids i
                       JOIN poi_layouts pl ON pl.layout_id = i.publicado
                                          AND pl.poi_id = i.poi_maps);

\echo '== 1. UNIQUE de pois.place_id: se espera ERROR duplicate key =='
SAVEPOINT antes_place_id;
INSERT INTO pois (place_id, display_name, full_address)
VALUES ('ChIJVerificacionPlanos001', 'El mismo local otra vez', 'Otra dirección');
ROLLBACK TO SAVEPOINT antes_place_id;

\echo '== 1b. Varios POIs sin place_id conviven: se espera INSERT 0 1 =='
INSERT INTO pois (display_name, full_address)
VALUES ('Segundo POI personalizado', 'Rúa Falsa 3 bis, Vigo');

\echo '== 2. CHECK sin place_id y sin full_address: se espera ERROR ck_pois_place_id_or_address =='
SAVEPOINT antes_vacio;
INSERT INTO pois (display_name) VALUES ('POI sin manera de localizarlo');
ROLLBACK TO SAVEPOINT antes_vacio;

\echo '== 3. CHECK de media coordenada: se espera ERROR ck_pois_coordinates_complete =='
SAVEPOINT antes_media_coordenada;
INSERT INTO pois (display_name, full_address, latitude)
VALUES ('POI con media coordenada', 'Rúa Falsa 1', 43.36);
ROLLBACK TO SAVEPOINT antes_media_coordenada;

\echo '== 4. postal_code conserva el cero inicial: se esperan 01001 y 15006, longitud 5 =='
SELECT postal_code, length(postal_code) AS longitud
FROM pois WHERE postal_code IN ('01001', '15006') ORDER BY postal_code;

\echo '== 5. UNIQUE de poi_layouts (layout_id, poi_id): se espera ERROR duplicate key =='
SAVEPOINT antes_vinculacion;
INSERT INTO poi_layouts (layout_id, poi_id, linked_at)
SELECT publicado, poi_maps, now() FROM ids;
ROLLBACK TO SAVEPOINT antes_vinculacion;

\echo '== 6. CHECK de contador negativo: se espera ERROR ck_poi_layouts_num_upvotes_non_negative =='
SAVEPOINT antes_contador;
UPDATE poi_layouts SET num_upvotes = -1
WHERE poi_layout_id = (SELECT min(poi_layout_id) FROM poi_layouts);
ROLLBACK TO SAVEPOINT antes_contador;

\echo '== 7. Query de purga (RN-30.3): se espera una fila, el borrador =='
SELECT layout_id, is_active FROM layouts
WHERE NOT is_active AND creation_date + INTERVAL '1 day' < now();

\echo '== 8. Borrado de cuenta del lector: se esperan 0 upvotes, 0 referencias y contador 0 =='
-- RN-70.2: los upvotes se borran ANTES que el usuario, decrementando en bloque.
UPDATE poi_layouts pl
   SET num_upvotes = pl.num_upvotes - d.c
  FROM (SELECT poi_layout_id, COUNT(*) AS c
          FROM upvotes WHERE user_id = (SELECT lector FROM fixture)
         GROUP BY poi_layout_id) d
 WHERE pl.poi_layout_id = d.poi_layout_id;
DELETE FROM upvotes WHERE user_id = (SELECT lector FROM fixture);
DELETE FROM users WHERE user_id = (SELECT lector FROM fixture);

SELECT (SELECT count(*) FROM upvotes) AS upvotes,
       (SELECT count(*) FROM user_layouts
         WHERE user_id = (SELECT lector FROM fixture)) AS referencias,
       (SELECT max(num_upvotes) FROM poi_layouts) AS contador_maximo;

\echo '== 9. Borrado de cuenta del autor: SET NULL en owner_id, CASCADE en user_layouts =='
DELETE FROM users WHERE user_id = (SELECT autor FROM fixture);

SELECT (SELECT count(*) FROM layouts WHERE owner_id IS NULL) AS planos_anonimizados,
       (SELECT count(*) FROM user_layouts) AS referencias,
       (SELECT count(*) FROM poi_layouts) AS vinculaciones;

\echo '== 10. Borrar un plano arrastra sus vinculaciones: se esperan 0 vinculaciones =='
DELETE FROM layouts WHERE layout_id = (SELECT publicado FROM ids);
SELECT count(*) AS vinculaciones FROM poi_layouts;

\echo '== 11. SET NULL de la autorreferencia: se espera forked_from_layout_id = NULL =='
INSERT INTO layouts (name, creation_date, update_date, is_active)
VALUES ('Original que se va a borrar', now(), now(), TRUE);
INSERT INTO layouts (name, creation_date, update_date, is_active, forked_from_layout_id)
VALUES ('Copia', now(), now(), TRUE,
        (SELECT layout_id FROM layouts WHERE name = 'Original que se va a borrar'));
DELETE FROM layouts WHERE name = 'Original que se va a borrar';
SELECT name, forked_from_layout_id FROM layouts WHERE name = 'Copia';

\echo '== 12. El índice (poi_id, num_upvotes DESC) sirve la ordenación =='
-- Se esperan un Index Scan sobre ix_poi_layouts_poi_id_num_upvotes y ningún Sort.
-- Con esta cantidad de filas el planificador puede preferir un Seq Scan; el
-- enable_seqscan = off fuerza la comparación y demuestra que el índice existe y
-- está en el orden correcto.
SET LOCAL enable_seqscan = off;
EXPLAIN (COSTS OFF)
SELECT pl.poi_layout_id, pl.layout_id, pl.num_upvotes
FROM poi_layouts pl
WHERE pl.poi_id = 1
ORDER BY pl.num_upvotes DESC;

ROLLBACK;
```

- [ ] **Paso 2: Ejecutarlo**

```bash
psql -h localhost -U tfg_app -d tfg -w -f Backend/scripts/verificacion-planos.sql
```

**Sin `ON_ERROR_STOP`**: los bloques 1, 2, 3, 5 y 6 provocan un error a propósito, y el `SAVEPOINT`
que los envuelve deja viva la transacción para los bloques siguientes.

Resultados esperados, bloque a bloque:

| Bloque | Esperado |
|---|---|
| 1 | `ERROR: duplicate key value violates unique constraint "ix_pois_place_id"` |
| 1b | `INSERT 0 1` |
| 2 | `ERROR: ... violates check constraint "ck_pois_place_id_or_address"` |
| 3 | `ERROR: ... violates check constraint "ck_pois_coordinates_complete"` |
| 4 | dos filas: `01001` y `15006`, ambas con longitud `5` |
| 5 | `ERROR: duplicate key value violates unique constraint "ix_poi_layouts_layout_id_poi_id"` |
| 6 | `ERROR: ... violates check constraint "ck_poi_layouts_num_upvotes_non_negative"` |
| 7 | una fila: el borrador, con `is_active = f` |
| 8 | `upvotes = 0`, `referencias = 0`, `contador_maximo = 0` |
| 9 | `planos_anonimizados = 2`, `referencias = 0`, `vinculaciones = 2` |
| 10 | `vinculaciones = 0` |
| 11 | una fila `Copia` con `forked_from_layout_id` a NULL |
| 12 | un `Index Scan` sobre `ix_poi_layouts_poi_id_num_upvotes`, **sin** nodo `Sort` |

El bloque 8 es el que más vale: demuestra que decrementar y borrar en ese orden deja el contador
cuadrado, que es justo lo que un `ON DELETE CASCADE` a secas no consigue. El 9 demuestra las dos
políticas de borrado conviviendo en la misma operación: `SET NULL` para el plano, `CASCADE` para la
referencia de biblioteca.

**Si el nombre de algún índice del `ERROR` no coincide** con el de la tabla, no cambies el script a
ciegas: mira el nombre real con `\d pois` y `\d poi_layouts` y corrige la expectativa. Los nombres
los genera `EFCore.NamingConventions` y son deterministas.

- [ ] **Paso 3: Comprobar que el `ROLLBACK` no dejó rastro**

```bash
psql -h localhost -U tfg_app -d tfg -w -c \
  "SELECT (SELECT count(*) FROM layouts) AS layouts, \
          (SELECT count(*) FROM pois) AS pois, \
          (SELECT count(*) FROM poi_layouts) AS poi_layouts, \
          (SELECT count(*) FROM user_layouts) AS user_layouts, \
          (SELECT count(*) FROM upvotes) AS upvotes;"
```

Expected: los cinco recuentos a `0`.

- [ ] **Paso 4: Registrar la verificación**

Añade al final de `docs/registro-de-verificacion.md`:

````markdown
## Registro: plan «Modelado de datos de planos, POIs, biblioteca y valoraciones»

Plan del 2026-08-25. Su texto vive en
`docs/superpowers/plans/2026-08-25-modelado-de-datos-de-planos.md`.

Etapa 1 de dos: documentos normativos y esquema. Sin tests automáticos, por el mismo motivo que los
dos planes de datos anteriores —EC-60.1 no obliga a ninguno aquí, y EC-60.2 prohíbe los de la
configuración fluida de EF Core—. Las reglas RN-30.1 a RN-30.5, RN-40.1 a RN-40.3 y RN-70.5 se
escriben en esta etapa y se implementan, con sus tests obligatorios, en la etapa 2.

| Tarea | Cómo se verificó | Resultado |
|---|---|---|
| 1. `arquitectura-de-datos.md` | `grep` de los nombres viejos y de los enlaces | *(rellenar al ejecutar)* |
| 2. `logica-de-negocio.md` | `grep` de las nueve reglas y de sus anclas | *(rellenar al ejecutar)* |
| 3. `especificacion-funcional.md` | `grep` de CU-01 a CU-17 y trazabilidad en los dos sentidos | *(rellenar al ejecutar)* |
| 4. `diseño-tfg.md` | `grep` de `PENDIENTE` | *(rellenar al ejecutar)* |
| 5. Entidades y configuración | Compilación, y `grep` de EF Core en `Domain` | *(rellenar al ejecutar)* |
| 6. Migración | Los once puntos del SQL, y `\d` de las cinco tablas | *(rellenar al ejecutar)* |
| 7. Verificación del esquema | Los doce bloques del script | *(rellenar al ejecutar)* |

Igual que en los registros anteriores, la tabla resume y esta subsección da, tarea por tarea, el
comando exacto y el resultado con todo su detalle. **Rellénala con lo que ocurrió de verdad, no con
lo que el plan esperaba**: EC-80.6 obliga a declarar lo que no se ha compilado ni ejecutado, y una
expectativa mal formulada del plan se corrige aquí, no se disimula.

### El script de verificación de planos

`Backend/scripts/verificacion-planos.sql` crea dos usuarios, dos POIs —uno de Google Maps y uno
personalizado—, dos planos, tres referencias de biblioteca, dos vinculaciones y un voto; ejecuta las
doce comprobaciones y termina en `ROLLBACK`, así que no deja rastro.

Los dos bloques que más valen son el 8 y el 9. El 8 demuestra que decrementar los contadores y
borrar los upvotes **antes** que el usuario deja `num_upvotes` cuadrado, que es exactamente lo que
un `ON DELETE CASCADE` a secas no consigue, porque un borrado en cascada no pasa nunca por la
aplicación: es la justificación entera de por qué el contador se mantiene en `Tfg.Application` y no
en un *trigger*. El 9 demuestra las dos políticas de borrado conviviendo en la misma operación:
`SET NULL` para el plano, que sobrevive anonimizado, y `CASCADE` para la referencia de biblioteca,
que es dato personal puro.

Los bloques 1, 2, 3, 5 y 6 provocan errores a propósito y por eso el script se ejecuta **sin**
`ON_ERROR_STOP`; cada uno va envuelto en su `SAVEPOINT`, que deja viva la transacción para los
bloques siguientes.

El bloque 4 comprueba el defecto más concreto que este plan corrige: `postal_code` conserva el cero
inicial de Álava (`01001`), que el `smallint` anterior perdía, y admite códigos por encima de 32 767,
que el `smallint` no podía ni almacenar.

El bloque 12 fuerza `enable_seqscan = off` porque con una decena de filas el planificador prefiere
recorrer la tabla entera; lo que demuestra es que el índice `(poi_id, num_upvotes DESC)` existe, está
en el orden correcto y sirve la ordenación sin un nodo `Sort`.
````

- [ ] **Paso 5: Actualizar el párrafo «Estado (agosto 2026)» de `CLAUDE.md`**

Sustituye en `CLAUDE.md` la enumeración de migraciones y de tablas para que refleje lo que hay tras
este plan: cuatro migraciones —`InitialCreate`, `AddCatalogAndPricing`, `AddSessions` y
`AddLayouts`—, y las cinco tablas nuevas de planos, POIs, biblioteca y valoraciones. Mantén la frase
de que sigue sin haber lógica de negocio: este plan no añade ni un manejador ni un controlador, y
`IAppDbContext` sigue exponiendo solo `Users`.

No reescribas el párrafo entero ni toques nada más del fichero: EC-80.4.

- [ ] **Paso 6: Commit**

```bash
git add Backend/scripts/verificacion-planos.sql docs/registro-de-verificacion.md CLAUDE.md
git commit -m "Verificación del esquema de planos, POIs, biblioteca y valoraciones"
```

---

## La etapa 2

No se detalla aquí, y no es un olvido: depende de decisiones que la especificación de diseño deja
fuera de alcance a propósito, y EC-80.2 prohíbe inventárselas. Lo que hay que decidir antes de poder
escribir ese plan:

1. **Los invariantes del JSON del plano.** Las diez características de
   `diseño-tfg.md#planos-validacion` están escritas en prosa y varias admiten más de una lectura:
   qué cuenta exactamente como «pasillo conectado», si una zona de producto puede tocar el borde, si
   dos elementos pueden solaparse parcialmente. Necesitan su propia especificación antes de poder
   convertirse en `Tfg.Domain/Layouts/Layout.cs` y en sus tests obligatorios de EC-60.1.
2. **Qué expone la API del editor.** El patrón «ID First» implica un endpoint de creación que
   devuelve el `layout_id` y un endpoint de autoguardado; falta decidir su granularidad —¿se envía
   el plano entero en cada cambio o solo el delta?— y su frecuencia.
3. **De dónde salen los datos del POI.** La vinculación necesita la API de Google Maps: falta
   decidir si se llama desde el frontend con el mapa embebido y el backend solo recibe el resultado,
   o si el backend consulta la API por su cuenta a través de un `IPlaceLookup`.

## Lo que falta para tener modelado todo el proyecto

Tras este plan, el esquema cubre usuarios, sesiones, catálogo, precios, listas de la compra, planos,
POIs, biblioteca y valoraciones. Lo que queda por modelar:

- **El recomendador por co-ocurrencia.** El documento de arquitectura de datos lo describe como
  consulta sobre `shopping_lists`, sin tablas propias; falta decidir si se materializa la matriz de
  co-ocurrencia o se calcula al vuelo.
- **La conversión del plano a grafo** para el cálculo de rutas, que sigue en el TO-DO del documento
  de arquitectura de datos.
- **La sugerencia de recetas por IA**, que todavía no tiene ni sección en el documento.
