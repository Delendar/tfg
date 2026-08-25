# Especificación: planos, POIs, biblioteca y valoraciones

Fecha: 2026-08-25
Estado: **diseñado, sin implementar**. Reemplaza las secciones «Planos de distribución»,
«Guardados», «Point of Interest», «Point of Interest Layouts» y «Upvotes» de
[docs/arquitectura-de-datos.md](/docs/arquitectura-de-datos.md), que quedan obsoletas cuando esto se
implemente.

## Objetivo

Dar soporte de datos al plano de distribución y a todo lo que cuelga de él: la biblioteca personal
del usuario, los puntos de venta reales a los que un plano se vincula y la valoración por par
plano-POI. Es el segundo bloque grande del esquema, después del catálogo y los precios, y el primero
que toca las funcionalidades de planos de
[diseño-tfg.md](/docs/dise%C3%B1o-tfg.md#funcionalidades-usuario-planos).

### El problema del diseño actual

Las cinco secciones existentes son de las más antiguas del documento. Arrastran defectos de tipo,
huecos funcionales y reglas de negocio que nunca se escribieron.

**Defectos de tipo y de integridad:**

1. **`poi.postal_code` es `smallint`.** Desborda: `int2` llega a 32 767 y los códigos postales
   españoles de Asturias (33xxx) en adelante no caben. Además pierde el cero inicial de Álava
   (01001) y Barcelona (08001), que no son números sino cadenas de cinco dígitos.
2. **`poi.street_number` es `smallint`.** No admite «s/n», «12-14» ni «3 bis», que son numeraciones
   reales y frecuentes.
3. **`poi.city_locality` y `poi.state_province` son `varchar(20)`.** «Santa Cruz de Tenerife» son 22
   caracteres.
4. **`poi.place_id` no es único.** El mismo supermercado se puede insertar dos veces y sus planos
   quedan partidos entre dos filas que representan el mismo lugar del mundo.
5. **`place_layouts` no tiene UNIQUE sobre `(layout_id, poi_id)`.** Nada impide vincular dos veces el
   mismo par.
6. **Ninguna clave ajena de estas cinco tablas declara su `ON DELETE`**, aunque
   [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta) sí dice qué debe pasar con cada una.
7. **`layouts.update_date` es nullable** sin motivo; el resto del esquema lo pone NOT NULL.
8. **`layouts.layout` no declara NOT NULL ni valor por defecto**, pese a que el patrón «ID First»
   crea la fila con el plano vacío.

**Incoherencias de nomenclatura:**

9. **`place_layouts` contradice la convención** de tabla en plural con PK de nombre corto
   ([EC-20.12](/docs/CODING_STANDARDS.md)), y su nombre ni siquiera casa con su propia clave ajena,
   que es `poi_id`. Lo mismo con `poi`, que es singular.
10. **El documento pide un índice sobre `place_id` en `place_layouts`**, columna que no existe en esa
    tabla.

**Huecos funcionales:**

11. **`layouts` no tiene nombre.** [Tu Biblioteca] y el listado de planos de un POI muestran filas
    indistinguibles entre sí.
12. **No se guardan las dimensiones de la cuadrícula.** Gridstack necesita el número de columnas para
    renderizar, y deducirlo del `max(posx + width)` del JSON falla en cuanto el usuario deja a
    propósito una franja vacía a la derecha o abajo.
13. **`poi` no tiene nombre ni coordenadas**, pese a que el flujo previsto es explorar un mapa
    embebido de Google Maps y que la [vinculación](/docs/dise%C3%B1o-tfg.md#vinculación) contempla
    «coordenadas aproximadas» como alternativa cuando el sitio no está en Maps.
14. **`poi` no se relaciona con `sites`.** El Gadis de Alfonso Molina pertenece a la cadena Gadis, que
    es la que tiene escaneo de precios, y hoy nada une los dos subsistemas.
15. **`num_upvotes` es un contador desnormalizado y nadie dice quién lo mantiene.**
16. **`is_active` e `is_draft` se solapan.** De sus cuatro combinaciones posibles solo tres significan
    algo, y ninguna regla dice cuál es cuál.
17. **Cuatro casos de uso de planos son epígrafes vacíos**: fork de un plano de terceros, guardado a
    [Tu Biblioteca], subida al repositorio público e importación.
18. **No existe ninguna regla de negocio de planos.** No hay RN-30 ni RN-40: ni permisos de edición,
    ni quién puede vincular, ni unicidad del upvote, ni purga de borradores.
19. **`diseño-tfg.md` deja una pregunta abierta**: «PENDIENTE: GESTION DE UN PLANO BORRADO POR EL
    USUARIO - SE ELIMINA DEL SISTEMA?».

## Decisiones tomadas

| Decisión | Elección | Motivo |
|---|---|---|
| Estados del plano | `is_active` (purga del ID First) + `is_published` (lo ven terceros); se elimina `is_draft` | Dos ejes independientes, cada uno con una sola responsabilidad |
| Vinculación y publicación | Acciones distintas: un plano privado puede estar vinculado a un POI | Permite preparar la vinculación antes de exponer el plano |
| Importar un plano ajeno | Solo inserta una fila en `user_layouts`; no duplica el plano | Un plano, una fila: las correcciones del autor llegan a todos los que lo tienen |
| Editar un plano ajeno | Copia al escribir: fila nueva con el JSON copiado y el editor como `owner_id` | El original conserva su autoría y sus upvotes; el importador obtiene su variante |
| Procedencia del fork | `forked_from_layout_id`, autorreferencia con `ON DELETE SET NULL` | Atribución sin impedir el borrado del original |
| Quién vincula | Solo el propietario del plano | El plano es suyo; a qué locales corresponde es una afirmación de autor |
| Quién crea un POI | Cualquier usuario autenticado | Un POI es un hecho del mundo, no propiedad de nadie |
| `num_upvotes` | Se conserva como columna, mantenida desde `Application` | La lista de planos de un POI se ordena y se muestra por votos; una columna real es más simple de ordenar y paginar que un agregado |
| Coherencia del contador | El borrado de cuenta borra los upvotes **explícitamente antes** que el usuario, decrementando en el mismo `UPDATE ... FROM` | Deja el `ON DELETE CASCADE` como red de seguridad que nunca llega a disparar, y mantiene la regla en `Application` |
| Búsqueda geográfica | Filtro de caja sobre `latitude`/`longitude`; **sin PostGIS** | Una extensión geoespacial es una dependencia nueva (EC-80.3) para un problema que aún no existe |
| Validación del JSONB | **Fuera de alcance**; la columna es `NOT NULL DEFAULT '[]'` | Es lógica del editor y del objeto de dominio, no del modelado de datos |
| Tests | **Ninguno** en este trabajo | EC-60.1 los exige en tres sitios y esto no cae en ninguno: POCOs sin lógica y configuración declarativa |

### Alternativas descartadas

- **Un *trigger* de PostgreSQL para mantener `num_upvotes`.** Es la única opción que sobrevive por sí
  sola al `ON DELETE CASCADE` del borrado de cuenta, porque un `AFTER DELETE ... FOR EACH ROW`
  también dispara en los borrados en cascada, que el manejador nunca ve fila a fila. Descartado
  porque ese punto débil desaparece si el manejador borra los upvotes explícitamente antes que el
  usuario, y el precio del *trigger* es alto: lógica de negocio fuera de `Tfg.Domain`, SQL a mano en
  el `Up` y el `Down` de la migración, y un contador que solo se puede probar contra un PostgreSQL
  real.
- **Eliminar `num_upvotes` y contar al vuelo con `COUNT`.** Es lo más simple y lo imposible de
  descuadrar: un dato, una fuente. Descartado porque el recuento se muestra en la lista y se usa para
  ordenarla, y una columna real hace esa ordenación y su paginación mucho más directas.
- **Copiar el plano al importarlo**, en vez de referenciarlo. Descartado porque cada usuario tendría
  una copia divergente desde el primer día y las correcciones del autor no llegarían a nadie.
- **Prohibir la edición de planos de terceros** sin más. Descartado porque deja sin respuesta el caso
  de uso «Edición de un plano de terceros» que la especificación funcional ya contempla.
- **Conservar `is_draft`.** Descartado porque «sin terminar» y «no publicado» resultaron ser lo mismo
  en cuanto se definió qué hace visible un plano.
- **Un solo campo de estado (`draft`/`saved`)** que fundiese `is_active` con la publicación.
  Descartado porque vincular y publicar deben poder separarse.

## Modelo de datos

Cinco tablas. Dos se renombran, y las cinco cambian.

### `layouts` *(revisada)*

| Nombre de atributo      | Tipo de dato     | Tipo de clave    | Constraints                             |
| ----------------------- | ---------------- | ---------------- | --------------------------------------- |
| `layout_id`             | SERIAL           | Primary Key      |                                         |
| `owner_id`              | integer          | FK users table   | NULL, ON DELETE SET NULL                |
| `name`                  | varchar(100)     |                  | NOT NULL, DEFAULT `'Plano sin título'`  |
| `description`           | varchar(500)     |                  | NULL                                    |
| `layout`                | JSONB            |                  | NOT NULL, DEFAULT `'[]'::jsonb`         |
| `grid_cols`             | smallint         |                  | NOT NULL, DEFAULT 12, CHECK > 0         |
| `grid_rows`             | smallint         |                  | NOT NULL, DEFAULT 12, CHECK > 0         |
| `creation_date`         | timestamp +TZ    |                  | NOT NULL                                |
| `update_date`           | timestamp +TZ    |                  | NOT NULL                                |
| `is_active`             | bool             |                  | NOT NULL, DEFAULT FALSE                 |
| `is_published`          | bool             |                  | NOT NULL, DEFAULT FALSE                 |
| `forked_from_layout_id` | integer          | FK layouts table | NULL, ON DELETE SET NULL                |

- `owner_id` admite NULL y borra con `SET NULL` porque al eliminarse una cuenta el plano se anonimiza
  en vez de eliminarse: otros usuarios pueden tenerlo importado
  ([RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta)). Un plano con `owner_id` NULL no lo
  puede modificar, vincular ni publicar nadie.
- `name` nace con un valor por defecto porque el patrón «ID First» crea la fila antes de que el
  usuario haya escrito nada.
- `description` es texto libre del autor:
  [RN-70.1](/docs/logica-de-negocio.md#701-anonimización-como-mínimo-exigible) obliga a vaciarlo al
  anonimizar la cuenta, no basta con poner `owner_id` a NULL.
- `layout` es NOT NULL con valor por defecto por la misma razón que `name`: la fila del ID First se
  crea con el plano vacío, y `'[]'` es un plano vacío válido mientras que NULL no es nada.
- `grid_cols` y `grid_rows` van en columnas propias y no dentro del JSON porque son metadatos del
  lienzo, no elementos del plano, y porque deducirlos del contenido borra las franjas vacías
  deliberadas. El 12 por defecto es el número de columnas por defecto de Gridstack.
- `is_active` e `is_published` son ejes independientes: el primero distingue el borrador purgable del
  plano guardado; el segundo, el plano privado del visible para terceros. Ver RN-30.2.
- `forked_from_layout_id` es una autorreferencia con `SET NULL`: borrar el plano original no debe
  impedirse ni arrastrar a sus copias, que son planos independientes con su propio autor.

Índices:

- `owner_id`, para «todos los planos de los que soy propietario».
- Índice **parcial** sobre `creation_date WHERE NOT is_active`. Es exactamente la fila que busca la
  purga de RN-30.3, y al ser parcial deja fuera del índice todos los planos vivos, que son la
  inmensa mayoría.

RN-30.5 —publicar exige al menos un POI vinculado— **no puede ser un CHECK**: cruza dos tablas. Se
valida en `Tfg.Application` antes del `UPDATE`.

*Queries* no-CRUD:

Query 1 - Recuperar los planos de los que un usuario es propietario.
Datos entrantes: `user_id`
Datos salientes: lista de `layout_id` & `name` & `update_date` & `is_published`

Query 2 - Purga de borradores. `is_active` = FALSE y `creation_date` + 1 día < ahora. Borrado
físico; el `CASCADE` de `user_layouts` arrastra la referencia del propietario. Ver RN-30.3.
Datos entrantes: void
Datos salientes: void

### `user_layouts` *(revisada)*

| Nombre de atributo | Tipo de dato  | Tipo de clave                 | Constraints                 |
| ------------------ | ------------- | ----------------------------- | --------------------------- |
| `user_id`          | integer       | Primary Key, FK users table   | NOT NULL, ON DELETE CASCADE |
| `layout_id`        | integer       | Primary Key, FK layouts table | NOT NULL, ON DELETE CASCADE |
| `saved_at`         | timestamp +TZ |                               | NOT NULL                    |

- `user_id` borra en cascada: la referencia de biblioteca es dato personal sin uso estadístico, y
  RN-70.2 la elimina físicamente con la cuenta.
- `layout_id` borra en cascada: sin plano no hay nada a lo que referirse.
- El propietario tiene **siempre** una fila aquí, insertada en la misma transacción que la fila de
  `layouts` durante el ID First. Así [Tu Biblioteca] es una única consulta sobre esta tabla y no una
  unión con `layouts.owner_id`, que además dejaría de encontrar los planos propios en cuanto la
  cuenta se anonimizase.
- `saved_at` ordena la biblioteca por lo más recientemente guardado.

La PK va en el orden `(user_id, layout_id)`: su prefijo `user_id` sirve la consulta principal sin
índice adicional. Índice extra sobre `layout_id`, que necesitan el borrado en cascada y la pregunta
inversa «quién tiene importado este plano».

*Queries* no-CRUD:

Query 1 - Recuperar la biblioteca de un usuario. JOIN `layouts` por `layout_id`, filtrando por
`is_active`.
Datos entrantes: `user_id`
Datos salientes: lista de `layout_id` & `name` & `update_date` & `is_published` & si el usuario es el
propietario

### `pois` *(renombrada desde `poi`, revisada)*

Se usa POI (*point of interest*) para referirse a los lugares reales que pueden tener un plano
vinculado. Sinónimos: *point of sale*, punto de venta, PoS, *salepoint*, *place*.

| Nombre de atributo | Tipo de dato     | Tipo de clave  | Constraints                    |
| ------------------ | ---------------- | -------------- | ------------------------------ |
| `poi_id`           | SERIAL           | Primary Key    |                                |
| `place_id`         | varchar(100)     |                | UNIQUE, NULL                   |
| `display_name`     | varchar(150)     |                | NOT NULL                       |
| `site_id`          | integer          | FK sites table | NULL, ON DELETE SET NULL       |
| `latitude`         | double precision |                | NULL, CHECK entre −90 y 90     |
| `longitude`        | double precision |                | NULL, CHECK entre −180 y 180   |
| `full_address`     | varchar(200)     |                | NULL                           |
| `street_name`      | varchar(150)     |                | NULL                           |
| `street_number`    | varchar(20)      |                | NULL                           |
| `apartment`        | varchar(20)      |                | NULL                           |
| `city_locality`    | varchar(100)     |                | NULL                           |
| `state_province`   | varchar(100)     |                | NULL                           |
| `postal_code`      | char(5)          |                | NULL                           |

- El nombre pasa a plural y la PK sigue siendo `poi_id`, por coherencia con `users`/`user_id` y
  `sites`/`site_id` (EC-20.12).
- `place_id` es el identificador de la API de Google Maps. El UNIQUE impide que el mismo local entre
  dos veces y parta sus planos entre dos filas. En PostgreSQL un índice UNIQUE admite varios NULL,
  así que no hace falta declararlo parcial: los POIs personalizados, sin `place_id`, conviven sin
  chocar entre sí.
- `display_name` es el nombre del sitio («Gadis Alfonso Molina»). Lo devuelve la API de Maps; si el
  POI es personalizado, lo escribe el usuario. Sin él, el listado de planos de un POI enseña una
  dirección postal en vez de un supermercado.
- `site_id` ata el local físico a la cadena con escaneo de precios. Es el único punto que une el
  subsistema de planos con el de precios. `SET NULL` porque el local sigue existiendo aunque se
  retire el sitio de scraping.
- `latitude` y `longitude` sitúan los POIs personalizados y permiten pintar los pines del mapa
  embebido.
- `street_number` es `varchar` y no numérico porque «s/n», «12-14» y «3 bis» son numeraciones reales.
- `postal_code` es `char(5)` y no numérico porque un código postal es una cadena de cinco dígitos con
  ceros a la izquierda significativos, no un número.

CHECK que convierten en constraint lo que el documento pedía en prosa:

- `place_id IS NOT NULL OR full_address IS NOT NULL`. Es el «se prevendrá que haya entradas vacías»:
  si el usuario no localiza el sitio en el mapa, tiene que escribir la dirección.
- `(latitude IS NULL) = (longitude IS NULL)`. Media coordenada no es una coordenada.

Índice sobre `site_id`. **No se usa PostGIS**: la búsqueda por cercanía del mapa se resuelve con un
filtro de caja sobre `latitude` y `longitude`, y una búsqueda geoespacial de verdad sería una
dependencia nueva ([EC-80.3](/docs/CODING_STANDARDS.md)) para un problema que aún no tenemos.

Como mínimos indispensables no se implementan parseos automáticos de direcciones —al usuario se le
piden los datos en campos separados— ni normalizadores ni verificaciones con servicios externos.

*Queries* no-CRUD:

Query 1 - Localizar un POI por su identificador de Google Maps.
Datos entrantes: `place_id`
Datos salientes: `poi_id` | void

Query 2 - POIs dentro de una caja geográfica, para el mapa embebido.
Datos entrantes: latitud y longitud mínimas y máximas
Datos salientes: lista de `poi_id` & `display_name` & `latitude` & `longitude`

### `poi_layouts` *(renombrada desde `place_layouts`, revisada)*

Guarda la relación entre un plano y el punto de venta que esquematiza. Un plano tiene una relación 1
a N con los POIs y un POI tiene una relación 0 a N con los planos.

| Nombre de atributo | Tipo de dato  | Tipo de clave    | Constraints                     |
| ------------------ | ------------- | ---------------- | ------------------------------- |
| `poi_layout_id`    | SERIAL        | Primary Key      |                                 |
| `layout_id`        | integer       | FK layouts table | NOT NULL, ON DELETE CASCADE     |
| `poi_id`           | integer       | FK pois table    | NOT NULL, ON DELETE CASCADE     |
| `num_upvotes`      | integer       |                  | NOT NULL, DEFAULT 0, CHECK ≥ 0  |
| `linked_at`        | timestamp +TZ |                  | NOT NULL                        |

- El nombre pasa a `poi_layouts` y la PK a `poi_layout_id`, por la convención EC-20.12 y porque
  `place_layouts` no casaba con su propia clave ajena `poi_id`.
- Ambas claves ajenas borran en cascada: la vinculación no significa nada sin sus dos extremos.
- `num_upvotes` pasa de `smallint` a `integer`. Quitar el techo de 32 767 cuesta dos bytes por fila.
- `UNIQUE (layout_id, poi_id)`: un par plano-POI se vincula una vez.
- `linked_at` registra cuándo se vinculó.

Índices:

- `(poi_id, num_upvotes DESC)`. Es la consulta principal del subsistema —los planos de un POI
  ordenados por valoración— y la sirve entera desde el índice, sin ordenación en memoria.
- `layout_id`, para el sentido inverso y para comprobar RN-30.5 antes de publicar.

*Queries* no-CRUD:

Query 1 - Recuperar los planos publicados de un POI, ordenados por valoración.
Datos entrantes: `poi_id`
Datos salientes: lista de `poi_layout_id` & `layout_id` & `name` & `num_upvotes`

Query 2 - Comprobar si un plano tiene alguna vinculación, antes de publicarlo (RN-30.5).
Datos entrantes: `layout_id`
Datos salientes: booleano

### `upvotes` *(revisada)*

De uso principalmente de lectura: es más probable consultar si un usuario ha votado que registrar un
voto nuevo. Al valorar el par plano-POI y no el plano suelto, un mismo plano puede resultar preciso
para un POI y no para otro.

| Nombre de atributo | Tipo de dato  | Tipo de clave                     | Constraints                 |
| ------------------ | ------------- | --------------------------------- | --------------------------- |
| `user_id`          | integer       | Primary Key, FK users table       | NOT NULL, ON DELETE CASCADE |
| `poi_layout_id`    | integer       | Primary Key, FK poi_layouts table | NOT NULL, ON DELETE CASCADE |
| `created_at`       | timestamp +TZ |                                   | NOT NULL                    |

- `user_id` borra en cascada: el upvote se elimina con la cuenta y no se anonimiza, porque es una
  opinión atribuida a una persona. Sin autor no se puede garantizar que un par plano-POI no acumule
  votos de la misma cuenta. La valoración de los pares afectados baja en consecuencia, y es el
  comportamiento correcto (RN-70.2).
- `poi_layout_id` borra en cascada: sin vinculación no hay nada que valorar.
- La PK compuesta es la que garantiza RN-40.2, un voto por usuario y par.
- RN-40.3 (no votar el plano propio) **no puede ser un CHECK**: para conocer al propietario hay que
  atravesar `poi_layouts` hasta `layouts`. Se valida en `Tfg.Application`, igual que RN-30.5.

El orden de la PK es `(user_id, poi_layout_id)`, invertido respecto al documento anterior. Las tres
operaciones que existen son: «¿ha votado este usuario este par?», que usa las dos columnas y es
indiferente al orden; «todos los votos de un usuario»; y el decremento en bloque del borrado de
cuenta. Las dos últimas necesitan `user_id` de prefijo. Índice adicional sobre `poi_layout_id`, para
el borrado en cascada y para recontar.

*Queries* no-CRUD:

Query 1 - Comprobar si un usuario ha votado un par plano-POI.
Datos entrantes: `user_id` & `poi_layout_id`
Datos salientes: booleano

Query 2 - Recuperar todos los pares que un usuario ha votado, para pintar el estado del botón en el
listado de un POI.
Datos entrantes: `user_id`
Datos salientes: lista de `poi_layout_id`

### Mantenimiento de `num_upvotes`

El contador lo mantiene `Tfg.Application`, en la misma transacción que la escritura del upvote:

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
atómica que RN-70.2 ya exige:

```sql
-- Borrado de cuenta (RN-70.2), en la transacción que ya existe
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

## El ciclo de vida de un plano

### Creación (CU-07, patrón «ID First»)

Al entrar en el editor se insertan en una transacción la fila de `layouts` —con `is_active` = FALSE,
`is_published` = FALSE, `layout` = `'[]'`, `name` por defecto, `owner_id` = el usuario— y su fila de
`user_layouts`. Se devuelve el `layout_id` al frontend, que a partir de ahí puede autoguardar. El
botón de guardar pone `is_active` = TRUE.

### Purga del borrador (RN-30.3)

Un plano con `is_active` = FALSE y más de un día de antigüedad se borra físicamente. Es el precio del
ID First: cada entrada en el editor deja una fila, y la mayoría no llegan a guardarse.

### Edición (CU-08)

Solo el propietario. Actualiza `layout`, `name`, `description`, las dimensiones y `update_date`. Si
el plano estaba publicado, el cambio es inmediatamente visible para quienes lo tengan importado: no
hay copias que sincronizar.

### Vinculación (CU-10)

Solo el propietario. Inserta en `poi_layouts`, creando antes el POI si no existía. Un plano privado
puede estar vinculado; la vinculación no lo hace visible.

### Publicación (CU-11)

`is_published` = TRUE, permitido solo si el plano tiene al menos una fila en `poi_layouts` (RN-30.5).
A partir de ahí aparece en el listado de sus POIs.

### Importación (CU-12)

Inserta una fila en `user_layouts` apuntando al plano de otro. No duplica nada. El importador puede
ver el plano, vincular a él una lista de la compra y calcular rutas, pero no editarlo.

### Fork (CU-09)

Cuando el importador pulsa editar, se crea una fila nueva de `layouts` con el JSON copiado,
`owner_id` = quien edita y `forked_from_layout_id` = el original; su fila de `user_layouts` pasa a
apuntar a la copia. El original conserva su autor, sus vinculaciones y sus upvotes.

### Borrado de la biblioteca (CU-13, RN-70.5)

Se borra la fila de `user_layouts`. Si además quien lo hace es el propietario y el plano **no** está
publicado, el plano se borra físicamente: nadie más lo tiene. Si está publicado, el plano sobrevive,
porque otros usuarios lo tienen importado y perderían el plano.

### Borrado de cuenta (CU-05, RN-70.2)

En la misma transacción: se decrementan los contadores y se borran los upvotes; se borran las filas
de `user_layouts`; se ponen a NULL `owner_id` y `description` de los planos de los que era
propietario. Los planos anonimizados sobreviven y ya nadie los puede modificar, vincular ni publicar.

Dos clases de plano se borran físicamente en vez de anonimizarse, porque la anonimización de
[RN-70.1](/docs/logica-de-negocio.md#701-anonimización-como-mínimo-exigible) solo se aplica cuando
borrar destruiría información que el sistema necesita, y estos no la contienen:

- Los **borradores** (`is_active` = FALSE), que nunca llegaron a guardarse.
- Los planos **no publicados que ningún otro usuario tiene en su biblioteca**. Un plano así, con
  `owner_id` a NULL, no aparecería en ninguna consulta del sistema: no está en el listado de ningún
  POI porque no está publicado, y no está en ninguna biblioteca. Anonimizarlo solo dejaría una fila
  invisible e inmodificable para siempre. Es el mismo criterio que RN-70.5 aplica cuando el
  propietario lo quita de su biblioteca estando vivo.

El orden importa: hay que evaluar quién más tiene el plano **antes** de borrar las filas de
`user_layouts` del usuario que se va, porque después el recuento de tenedores ya no distingue entre
«nadie lo tenía» y «solo lo tenía él».

## Reglas de negocio nuevas

Se abren dos decenas siguiendo la plantilla de
[logica-de-negocio.md](/docs/logica-de-negocio.md#plantilla).

**RN-30, planos:**

| ID      | Nombre                   | Enunciado                                                                                              |
| ------- | ------------------------ | ------------------------------------------------------------------------------------------------------ |
| RN-30.1 | Propiedad y edición      | Solo `owner_id` modifica un plano. Con `owner_id` NULL no lo modifica nadie                              |
| RN-30.2 | Ciclo de vida            | `is_active` distingue el borrador purgable del plano guardado; `is_published`, el privado del visible     |
| RN-30.3 | Purga de borradores      | `is_active` = FALSE y `creation_date` + 1 día < ahora ⇒ borrado físico                                   |
| RN-30.4 | Fork                     | Editar un plano ajeno crea una copia con el editor como propietario y `forked_from_layout_id` al original |
| RN-30.5 | Requisito de publicación | `is_published` solo pasa a TRUE si el plano tiene al menos un POI vinculado                               |

**RN-40, vinculación y valoración:**

| ID      | Nombre       | Enunciado                                                                                       |
| ------- | ------------ | ----------------------------------------------------------------------------------------------- |
| RN-40.1 | Vinculación  | Solo el propietario vincula y desvincula su plano. Cualquier usuario autenticado puede crear un POI |
| RN-40.2 | Upvote único | Un usuario, un voto por par plano-POI                                                             |
| RN-40.3 | Sin autovoto | Un usuario no puede votar un par cuyo plano le pertenece                                          |

**RN-70, ampliación:**

| ID      | Nombre                                | Enunciado                                                                                                                              |
| ------- | ------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------- |
| RN-70.5 | Borrado de un plano de la biblioteca  | Quitarlo de [Tu Biblioteca] borra la referencia; si quien lo hace es el propietario y el plano no está publicado, el plano se borra físicamente |

Además se retoca **RN-70.2** en tres puntos:

1. Hoy dice que los upvotes «se eliminan»; hay que añadir que se borran explícitamente **antes** que
   el usuario, decrementando `num_upvotes` en la misma transacción.
2. Hoy dice que los planos del usuario «se anonimizan» sin excepción; hay que acotar que los
   borradores y los planos no publicados que nadie más tiene en su biblioteca se borran
   físicamente, por aplicación de RN-70.1.
3. Hay que fijar el orden: los tenedores de cada plano se cuentan antes de borrar las filas de
   `user_layouts` del usuario.

## Errores y casos límite

- **Vincular a un POI ya vinculado.** El UNIQUE lo rechaza; la aplicación devuelve un conflicto, no
  un error de servidor.
- **Publicar sin POI vinculado.** Se rechaza en `Application` (RN-30.5); no hay CHECK que lo pueda
  cubrir.
- **Desvincular el último POI de un plano publicado.** Deja un plano publicado sin POI, que es
  invisible: no aparece en ningún listado. Se resuelve poniendo `is_published` a FALSE en la misma
  transacción.
- **Editar un plano anonimizado.** `owner_id` NULL no coincide con ningún usuario; se rechaza por
  RN-30.1. Quien lo quiera cambiar hace un fork.
- **Fork de un plano que luego se borra.** `forked_from_layout_id` queda a NULL. La copia es un plano
  independiente y no se ve afectada.
- **Dos POIs que resultan ser el mismo local.** El UNIQUE de `place_id` cubre el caso en que ambos
  vienen de Maps. Dos POIs personalizados con la misma dirección escrita de distinta forma no se
  detectan: es el precio de no normalizar direcciones, y está asumido.
- **Contador negativo.** El CHECK `num_upvotes ≥ 0` convierte en error inmediato lo que sería una
  deriva silenciosa.
- **Retirar un upvote que no existe.** El `DELETE` afecta a cero filas; la aplicación comprueba el
  número de filas afectadas antes de decrementar, para no restar de más.

### Lo que este diseño deliberadamente no cubre

- **La validación del contenido del JSONB.** Las diez características de
  [diseño-tfg.md](/docs/dise%C3%B1o-tfg.md#planos-validacion) —conectividad de pasillos, adyacencia de
  las zonas de producto, solapamiento de elementos— son invariantes del objeto de dominio y del
  editor. Merecen su propia especificación cuando se aborde el editor; entonces sí aplicará EC-60.1,
  que las declara de test obligatorio.
- **Los manejadores y los controladores.** Este trabajo llega hasta la migración, igual que los dos
  bloques de datos anteriores.
- **La conversión del plano a grafo** para el cálculo de rutas, que sigue en el TO-DO del documento de
  arquitectura de datos.
- **La normalización y verificación de direcciones** con servicios externos, que el propio documento
  ya lista como mejora futura.
- **La moderación de planos publicados.** No hay denuncia, retirada ni revisión: cualquier plano
  vinculado y publicado es visible.

## Impacto en los documentos

| Documento                    | Cambio                                                                                                                                                                     |
| ---------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `arquitectura-de-datos.md`   | Reescritura de las cinco secciones con el modelo de arriba: tablas en formato Markdown como `users` y `user_sites`, `ON DELETE` justificado en cada clave ajena, índices y *queries* no-CRUD |
| `logica-de-negocio.md`       | Alta de RN-30.1 a RN-30.5, RN-40.1 a RN-40.3 y RN-70.5; retoque de RN-70.2                                                                                                   |
| `especificacion-funcional.md`| Numeración de los casos de uso de planos como CU-07 a CU-17, y redacción completa de los siete que hoy están vacíos o solo existen como título                                |
| `diseño-tfg.md`              | Resolver el `PENDIENTE` sobre el borrado de un plano remitiendo a RN-70.5; dejar dicho en `#planos-estructura` que las dimensiones de la cuadrícula van en columnas propias y no en el JSON |
| `registro-de-verificacion.md`| Entrada del plan con los comandos ejecutados                                                                                                                                 |
| `CLAUDE.md`                  | Actualizar el párrafo «Estado (agosto 2026)» al terminar                                                                                                                     |

Los casos de uso quedan numerados así, continuando desde CU-06:

| ID    | Caso de uso                                | Estado                             |
| ----- | ------------------------------------------ | ---------------------------------- |
| CU-07 | Creación de un plano (ID First)            | ya redactado; numerar y enlazar RN |
| CU-08 | Edición de un plano propio                 | ya redactado; numerar y enlazar RN |
| CU-09 | Fork de un plano de terceros               | redactar                           |
| CU-10 | Vinculación de un plano a un POI           | redactar                           |
| CU-11 | Publicación de un plano                    | redactar                           |
| CU-12 | Importación de un plano a [Tu Biblioteca]  | redactar                           |
| CU-13 | Borrado de un plano de [Tu Biblioteca]     | redactar                           |
| CU-14 | Acceso a [Tu Biblioteca]                   | ya redactado; numerar y enlazar RN |
| CU-15 | Acceso y visualización de un plano         | ya redactado; numerar y enlazar RN |
| CU-16 | Listado de planos de un POI                | redactar                           |
| CU-17 | Upvote y retirada de upvote                | redactar                           |

En las secciones que se toquen se corrigen los enlaces `/Documentacion/...`, ruta que ya no existe.
Solo en esas secciones: EC-80.4 prohíbe reformatear lo ajeno al cambio.

## Impacto en el código

**`Tfg.Domain/Layouts/`** (directorio ya previsto en [file_structure.md](/docs/file_structure.md)):

- `Layout.cs`, `UserLayout.cs`, `PoiLayout.cs`, `Upvote.cs`

**`Tfg.Domain/PointsOfSale/`**, junto a `Site` y `UserSite`, porque un POI es un punto de venta:

- `Poi.cs`

**`Tfg.Infrastructure/Persistence/Configurations/`**, una por entidad:

- `LayoutConfiguration.cs`, `UserLayoutConfiguration.cs`, `PoiConfiguration.cs`,
  `PoiLayoutConfiguration.cs`, `UpvoteConfiguration.cs`

Los CHECK se declaran con `builder.ToTable(t => t.HasCheckConstraint(...))`; el valor por defecto de
la columna JSONB, con `HasDefaultValueSql("'[]'::jsonb")`; el índice parcial de la purga, con
`HasFilter`.

**`AppDbContext`**: cinco `DbSet` nuevos. **`IAppDbContext` no se toca**: sigue exponiendo solo
`Users`, según el criterio del repositorio de que un `DbSet` sube al puerto cuando un manejador lo
necesita, y aquí todavía no hay manejadores.

**Migración `AddLayouts`**, generada con el `-o Persistence/Migrations` obligatorio.

## Pruebas

**Ninguna prueba automatizada en este trabajo.** [EC-60.1](/docs/CODING_STANDARDS.md) exige test en
tres sitios —reglas RN implementadas en `Domain`, invariantes del plano y parseo de formatos
externos— y esto no cae en ninguno: son POCOs sin lógica y configuración declarativa. Añadirlas por
iniciativa propia infringiría EC-60.3.

La verificación es un script SQL, `scripts/verificacion-planos.sql`, siguiendo el patrón de
`verificacion-esquema.sql` y `verificacion-sesiones.sql`. Comprueba con datos de prueba, dentro de
una transacción que se revierte:

1. El UNIQUE de `pois.place_id` rechaza el duplicado y admite varios POIs personalizados sin
   `place_id`.
2. El CHECK rechaza un POI sin `place_id` y sin `full_address`.
3. El CHECK rechaza una latitud sin longitud.
4. `postal_code` conserva el cero inicial de «01001» y admite «52001», los dos casos que el
   `smallint` anterior rompía.
5. El UNIQUE de `poi_layouts (layout_id, poi_id)` rechaza la vinculación duplicada.
6. El CHECK rechaza `num_upvotes` negativo.
7. Borrar un usuario pone a NULL el `owner_id` de sus planos y borra en cascada sus filas de
   `user_layouts` y sus upvotes.
8. Borrar un plano arrastra sus `poi_layouts` y, a través de ellos, sus upvotes.
9. El plan de ejecución de la consulta «planos de un POI ordenados por votos» usa el índice
   `(poi_id, num_upvotes DESC)` y no una ordenación en memoria.
