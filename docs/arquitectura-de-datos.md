# Arquitectura de datos

## Naming conventions

Naming conventions according to PostgreSQL naming convertions. More at [PostgreSQL Naming Conventions](https://www.geeksforgeeks.org/postgresql/postgresql-naming-conventions/)

## Fundamentos

### Sistema

En el sistema se pueden identificar los siguientes componentes a definir su estructura de datos:

- Un usuario invitado. No está registrado ni se lleva a cabo ningún tipo de registro sobre él.
- Un usuario registrado. Existe cuando se crea el registro de un usuario en la base de datos. Se registran datos sobre este usuario.
- Planos de distribución.

## Sesiones y tokens de refresco

Dos tablas sostienen la sesión de usuario. Ninguna de las dos guarda el JWT de acceso: ese se
verifica por firma y no toca la base de datos. Lo único que se persiste es lo que hay que poder
revocar. Ver [RN-20.3](/docs/logica-de-negocio.md#203-emisión-de-sesión),
[RN-20.4](/docs/logica-de-negocio.md#204-refresco-y-rotación-del-token-de-refresco) y
[RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión).

tabla [sessions]

La familia: un inicio de sesión, una fila. Vive mientras el usuario siga refrescando y no supere el
tope absoluto.

1. `session_id`. Tipo de dato: serial. PK. Identificador subrogado; no se expone nunca al cliente,
   que solo recibe el secreto opaco del token de refresco.
2. `user_id`. Tipo de dato: int. FK a [users](#usuario) con `ON DELETE CASCADE`. NOT NULL. El
   `CASCADE` es lo que cumple [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta): borrar
   la cuenta borra físicamente las sesiones y, a través de ellas, sus tokens. Aquí no se anonimiza
   nada, porque una sesión no aporta al recomendador y es un dato personal puro.
3. `created_at`. Tipo de dato: timestamp with time zone. NOT NULL. Momento del inicio de sesión y
   origen del tope absoluto.
4. `absolute_expires_at`. Tipo de dato: timestamp with time zone. NOT NULL. `created_at` + 30 días,
   materializado en vez de calculado al vuelo, para que cambiar la política no altere
   retroactivamente las sesiones ya abiertas.
5. `revoked_at`. Tipo de dato: timestamp with time zone. NULL significa sesión viva.
6. `revoked_reason`. Tipo de dato: smallint(int2). NULL mientras la sesión esté viva. Enum
   persistido como entero, igual que `match_status`: 0 cierre de sesión, 1 reuso detectado, 2
   cambio de contraseña. Distinguir un cierre de sesión normal de un robo detectado es lo que hace
   diagnosticable el sistema.

Por razones de velocidad de respuesta se crea un índice para el siguiente atributo:

- `user_id`, para revocar o listar de una vez todas las sesiones de un usuario.

tabla [refresh_tokens]

Cada eslabón de la cadena de rotación. Un token se canjea una sola vez y emite a su sucesor.

1. `token_id`. Tipo de dato: serial. PK. Identificador subrogado, nunca expuesto.
2. `session_id`. Tipo de dato: int. FK a [sessions](#sesiones-y-tokens-de-refresco) con
   `ON DELETE CASCADE`. NOT NULL. Los tokens acompañan a su familia cuando esta se purga o se borra
   la cuenta.
3. `token_hash`. Tipo de dato: varchar(64). NOT NULL, UNIQUE. SHA-256 hexadecimal del secreto: 64
   caracteres exactos. Sin salt, porque el hash tiene que ser determinista para poder buscarse por
   índice; la justificación completa está en
   [RN-SEG-02](/docs/logica-de-negocio.md#rn-seg-02-generación-y-almacenamiento-de-tokens-de-refresco).
4. `created_at`. Tipo de dato: timestamp with time zone. NOT NULL. Momento de emisión.
5. `expires_at`. Tipo de dato: timestamp with time zone. NOT NULL. `created_at` + 7 días,
   **recortado** al `absolute_expires_at` de su sesión: un token nunca puede sobrevivir a su
   familia.
6. `used_at`. Tipo de dato: timestamp with time zone. Momento del canje; NULL mientras no se haya
   usado. Es el mecanismo entero de detección de reuso, y por eso los tokens canjeados no se
   borran: se marcan. Un token borrado y un token que nunca existió son indistinguibles.

El índice UNIQUE de `token_hash` es a la vez la clave de búsqueda del refresco y la garantía de que
no hay colisiones.

El secreto que ve el cliente son 32 bytes de un generador criptográfico, codificados en Base64Url:
43 caracteres. Es lo único que sale del servidor y no se guarda en ninguna parte.

Queries útiles:
Query 1 - Canjear un token de refresco. JOIN [sessions](#sesiones-y-tokens-de-refresco) por
`session_id`. Un token es válido si `used_at` IS NULL, `expires_at` > ahora, `sessions.revoked_at`
IS NULL y `sessions.absolute_expires_at` > ahora.
Datos entrantes: `token_hash`
Datos salientes: `user_id` & `session_id` & `token_id` & el veredicto de validez
Query 2 - Marcar un token como canjeado.
Datos entrantes: `token_id`
Datos salientes: void. `UPDATE refresh_tokens SET used_at = now() WHERE token_id = ... AND used_at
IS NULL`. La condición del `WHERE` no es redundante: es lo que hace atómico el canje frente a dos
peticiones simultáneas.
Query 3 - Revocar una familia.
Datos entrantes: `session_id` & `revoked_reason`
Datos salientes: void.
Query 4 - Revocar todas las sesiones de un usuario salvo una. La usa el cambio de contraseña.
Datos entrantes: `user_id` & `session_id` a conservar & `revoked_reason`
Datos salientes: void.
Query 5 - Purga de sesiones. Elimina las familias con `absolute_expires_at` < ahora o con
`revoked_at` anterior a hace 7 días. El `CASCADE` arrastra sus tokens. Ver
[RN-70.4](/docs/logica-de-negocio.md#704-purga-de-sesiones-caducadas).
Datos entrantes: void
Datos salientes: void

## Usuario

tabla [users]

Datos a guardar sobre el usuario:

| Nombre de atributo  | Tipo de dato  | Tipo de clave | Constraints       |
| ------------------- | ------------- | ------------- | ----------------- |
| `user_id`           | SERIAL        | Primary Key   |                   |
| `email`             | varchar(200)  |               | UNIQUE, NOT NULL  |
| `username`          | varchar(50)   |               | UNIQUE, NOT NULL  |
| `password_hash`     | varchar(255)  |               | NOT NULL          |
| `is_verified`       | bool          |               | NOT NULL          |

Cabe mencionar que las contraseñas se guardarán encriptadas y las comprobaciones para iniciar sesión se realizarán directamente contra el hash encriptado.

Se especifican las funciones CRUD que se deben de implementar para el correcto funcionamiento del sistema.

Función 1 - Crear un usuario.
Datos entrantes: `username` & `email` & `encoded_pass_hash`.
Datos salientes: void.
Función 2 - Recuperar `user_id`.
Datos proporcionaods: `email` | `username`
Datos salientes: `user_id`
Función 3 - Recuperar datos de usuario.
Datos proporcionados: `user_id` | `email` | `username`.
Datos salientes: `username` & `email`.
Función 4 - Actualizar contraseña.
Datos proporcionados: `encoded_pass_hash`.
Datos salientes: void.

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
- `forked_from_layout_id`, para el `ON DELETE SET NULL` de la autorreferencia
  ([RN-30.4](/docs/logica-de-negocio.md#304-fork-de-un-plano-ajeno)). Lo crea EF Core por
  convención, al ser una clave ajena sin índice explícito.

[RN-30.5](/docs/logica-de-negocio.md#305-requisito-de-publicación) —publicar exige al menos un POI
vinculado— **no puede ser un CHECK**, porque cruza dos tablas. Se valida en `Tfg.Application` antes
del `UPDATE`.

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar los planos de los que un usuario es propietario.
Datos entrantes: `user_id`
Datos salientes: lista de `layout_id` & `name` & `update_date` & `is_published`
Query 2 - Purga de borradores. Elimina las filas con `is_active` = FALSE y `creation_date` anterior
a `now() - INTERVAL '1 day'`. Borrado físico; el `CASCADE` de
[user_layouts](#guardados) arrastra la referencia del propietario. Ver
[RN-30.3](/docs/logica-de-negocio.md#303-purga-de-borradores).
Datos entrantes: void
Datos salientes: void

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

El modelado `full_address` se extrae por compatibilidad de las especificaciones de los POI de Google Maps:

| FIELD          | REQUIRED  | DESCRIPTION                                  | EXAMPLE                                     |
| -------------- | --------- | -------------------------------------------- | ------------------------------------------- |
| Full_Address   | PREFERRED | Contains the full formatted address (see 1.) | 20 W 34th St, Suite 201, New York, NY 10011 |
| Street_Number  | PREFERRED | Parsed out address                           | 20                                          |
| Street_Name    | PREFERRED | Parsed out address                           | West 34th Street                            |
| Apartment      | PREFERRED | Parsed out address                           | Suite 201                                   |
| City_Locality  | PREFERRED | Parsed out address                           | New York                                    |
| State_Province | PREFERRED | Parsed out address                           | NY                                          |
| Postal_Code    | PREFERRED | Parsed out address                           | 10011                                       |

1. Contains the full formatted address including all available details (street number, street name, town/city, state/province/region, country and postal code).

### Posibles futuras mejoras

1. Uso de servicios externos para normalizar direcciones.
2. Uso de servicios externos para verificar direcciones.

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
  ordenados por valoración— y sirve el filtro y la ordenación sin un nodo `Sort`. No es un índice
  cubridor: `poi_layout_id` y `layout_id` se leen del *heap*.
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

## Sistema de recomendación por co-ocurrencia

### Catálogo normalizado de productos

Diseño completo, con las decisiones descartadas y sus motivos, en
[la especificación de catálogo y escaneo de precios](/docs/superpowers/specs/2026-08-22-catalogo-y-escaneo-de-precios-design.md#modelo-de-datos).
Cuatro tablas: los **conceptos** (`catalog_items`), sus **variantes** con atributos
(`catalog_terms`), las **erratas y formas de escritura reales del scraping** (`catalog_term_synonyms`)
y el **vocabulario de atributos** (`product_attributes`).

tabla [catalog_items]

Los conceptos del catálogo, en torno a 150 filas. Es la clave del recomendador por co-ocurrencia.
Antes era el propio producto (`item_id` + `name` = «Leche»); ahora es el concepto del que cuelgan
sus variantes en `catalog_terms` («Leche», no «Leche sin lactosa»). Es de solo lectura: los
elementos se añaden desde el sistema, el usuario no tiene acceso a añadir conceptos nuevos.

| Nombre de atributo | Tipo de dato | Tipo de clave | Constraints      |
| ------------------ | ------------ | ------------- | ---------------- |
| `item_id`          | SERIAL       | Primary Key   |                  |
| `name`             | varchar(100) |               | NOT NULL, UNIQUE |

tabla [catalog_terms]

Lo que ve el usuario en el desplegable de autocompletado, y a la vez el léxico del emparejador de
scraping. Cada concepto tiene al menos un término «desnudo» (`label` = «Leche», `attributes`
vacío), de modo que el autocompletado consulta una sola tabla.

| Nombre de atributo | Tipo de dato | Tipo de clave          | Constraints                 |
| ------------------ | ------------ | ---------------------- | --------------------------- |
| `term_id`          | SERIAL       | Primary Key            |                             |
| `item_id`          | integer      | FK catalog_items table | NOT NULL, ON DELETE CASCADE |
| `label`            | varchar(120) |                        | NOT NULL, UNIQUE            |
| `attributes`       | JSONB        |                        | NOT NULL, DEFAULT `'{}'`    |

`label` es el texto que ve el usuario, p. ej. «Leche sin lactosa». `attributes` son los atributos
deducidos del término, en JSON, p. ej. `{"lactosa":"sin"}`. `item_id` borra en cascada: un término
no significa nada sin su concepto.

Índices:

- `item_id`, para recuperar rápido todos los términos de un concepto.
- GIN con `gin_trgm_ops` sobre `label`, para un autocompletado tolerante a erratas. Requiere la
  extensión `pg_trgm` de PostgreSQL.

tabla [catalog_term_synonyms]

Las variantes de escritura reales del corpus de scraping: `s/lactosa`, `desnat.`, `0% m.g.`,
plurales. Absorbe la suciedad de los catálogos sin ensuciar los `label` que ve el usuario en el
desplegable.

| Nombre de atributo | Tipo de dato | Tipo de clave          | Constraints                 |
| ------------------ | ------------ | ---------------------- | --------------------------- |
| `synonym`          | varchar(120) | Primary Key            |                             |
| `term_id`          | integer      | FK catalog_terms table | NOT NULL, ON DELETE CASCADE |

`term_id` borra en cascada: un sinónimo no significa nada sin su término.

tabla [product_attributes]

El vocabulario de atributos del catálogo, cuatro filas, cargado por el mismo *seeder* que carga el
catálogo. `is_restrictive` es lo que hace cumplir la decisión de que un atributo restrictivo (p.
ej. «sin lactosa») es un filtro duro en el escaneo de precios y nunca se relaja, mientras que uno
relajable (p. ej. «desnatada») sí se puede degradar. Valores iniciales: `lactosa` y `gluten`
restrictivos; `grasa` y `tratamiento` relajables.

| Nombre de atributo | Tipo de dato | Tipo de clave | Constraints             |
| ------------------ | ------------ | ------------- | ----------------------- |
| `attribute_key`    | varchar(30)  | Primary Key   |                         |
| `is_restrictive`   | bool         |               | NOT NULL, DEFAULT FALSE |

## Listas de la compra

tabla [shopping_lists]

Lista para guardar las listas de la compra de los ususarios

Datos a guardar:

1. `list_id`. Tipo de dato: serial. PK Identificador único
2. `user_id`. Tipo de dato: int. FK a [user](#usuario) con `ON DELETE SET NULL`. Admite NULL porque al borrarse una cuenta la lista se anonimiza en vez de eliminarse, para no perder el corpus del recomendador. Una lista con `user_id` NULL deja de ser accesible sin tocar ninguna consulta: toda consulta de usuario filtra por `user_id` = <id> y en SQL nada es igual a NULL. Ver [RN-70.2](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).
3. `is_active`. Tipo de dato: bool. Para indicar si la lista sigue siendo accessible por el usuario para ser recuperada o ha sido eliminada. DEFAULT A TRUE No se eliminará para mentener información para el sistema de recomendaciones. La desactivación solo se aplica a las listas que aportan algo al recomendador —dos o más productos comprados—; las demás se eliminan físicamente al borrarlas el usuario. Ver [RN-70.3](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).
4. `creation_date`. Tipo de dato: timestamp with time zone.Fecha de creación de la lista
5. `deactivation_date`. Tipo de dato: timestamp with time zone.Fecha en la que la lista ha dejado de estar activa (se actualiza `is_active` a FALSE) y por ende inaccesible para el usuario, es decir, la ha borrado.
6. `num_items`. Tipo de dato: smallint(int2). Numero de items en la lista para saber si se pueden añadir más o no. Un límite alto pero que no permita meter infinitos productos. i.e. 100 items.

Por razones de velocidad de respuesta se crearan índices para los siguientes atributos:

- `user_id`, así al querer recuperar las listas de la compra del usuario será más rápido.

tabla [shopping_list_items]

Lista para guardar los productos de cada item de una lista de la compra. La clave primaria pasa a
ser subrogada: `(list_id, item_id)` no vale porque un usuario querrá poner «leche sin lactosa» y
«leche entera» en la misma lista, y las dos son el mismo concepto (`item_id`).

1. `list_item_id`. Tipo de dato: serial. PK. Identificador único de la fila.
2. `list_id`. Tipo de dato: int. FK a [shopping_lists](#listas-de-la-compra) con `ON DELETE CASCADE`, para que los items acompañen a la lista cuando esta se elimina físicamente ([RN-70.3](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos)). NOT NULL.
3. `term_id`. Tipo de dato: int. FK a [catalog_terms](#catálogo-normalizado-de-productos) con `ON DELETE RESTRICT`, para que un retoque del *seeder* no pueda borrar un término que alguien tiene en su lista. NULL.
4. `custom_name`. Tipo de dato: varchar(100). Texto libre para lo que el catálogo no cubra (p. ej. «pan de la panadería de abajo»): se guarda, se muestra y se marca, pero no se escanea ni alimenta al recomendador. NULL.
5. `quantity`. Tipo de dato: smallint(int2). Cantidad del ítem. DEFAULT VALUE 1, not-null constraint. En la lógica de negocio a la hora de registrar productos en una lista de la compra se especificará que pueda entrar por parámetro el número de cantidades, si no se indica entonces se añadirá con valor default a 1.
6. `is_bought`. Tipo de dato: bool. Indica si el usuario ya ha marcado el producto como comprado. La lista de la compra se presenta como una lista de casillas: sin marcar es `is_bought`=FALSE (pendiente) y marcada es `is_bought`=TRUE (comprado). NOT NULL, DEFAULT A FALSE.

   Antes se llamaba `is_active` con la polaridad invertida. Se renombró porque `is_active` significa cosas distintas en tres tablas —en [shopping_lists](#listas-de-la-compra) es «no borrada» y en [layouts](#planos-de-distribución) es «llegó a guardarse»— y porque aquí no describe un estado de la fila sino un hecho del mundo.

   Es además el atributo que alimenta al recomendador: la co-ocurrencia se calcula sobre productos **comprados** juntos, no sobre productos listados juntos.

`term_id` nulo con `custom_name` relleno es la vía de escape de texto libre. Un `CHECK` obliga a
que exactamente uno de los dos esté presente en cada fila. El `item_id` (el concepto) que necesita
el recomendador se obtiene por *join* con [catalog_terms](#catálogo-normalizado-de-productos), no
se duplica aquí.

Queries útiles:
Query 1 - Recuperar todos los items pendientes de una lista (`is_bought`=FALSE). JOIN [catalog_terms](#catálogo-normalizado-de-productos) por `term_id` cuando no es NULL.
Datos entrantes: `list_id`
Datos salientes, múltiples: `list_item_id` & `term_id` & [term]`label` & `custom_name` & `quantity`
Query 2 - Recuperar todos los items comprados de una lista (`is_bought`=TRUE). JOIN [catalog_terms](#catálogo-normalizado-de-productos) por `term_id` cuando no es NULL.
Datos entrantes: `list_id`
Datos salientes, múltiples: `list_item_id` & `term_id` & [term]`label` & `custom_name` & `quantity`

## Web Scraping

### Centros compatibles

tabla [sites]

Datos a guardar:

1. `site_id`. Tipo de dato: serial. PK. Identificador autogenerado único. (único)
2. `name`. Tipo de dato: varchar(100). Nombre de la página, sitio web.
3. `brand`. Tipo de dato: varchar(50). Nombre de la marca del sitio de scraping.
4. `catalog_url`. Tipo de dato: varchar(500). URL del catálogo a hacer web scraping. (único)

Queries útiles:
Query 1 - Recuperar url de scraping
Datos entrantes: `site_id` | `name` | `brand`
Datos salientes: `catalog_url`

### Suscripciones a centros de venta

tabla [user_sites]

Las suscripciones del usuario a puntos de venta compatibles con el escaneo de precios. Sostiene las
acciones de «suscribirse» y «desuscribirse» del catálogo de funcionalidades, que hasta ahora no
tenían tabla propia. El escaneo de precios de una lista solo busca ofertas en los sitios a los que
el usuario está suscrito.

| Nombre de atributo | Tipo de dato | Tipo de clave               | Constraints                 |
| ------------------ | ------------ | --------------------------- | --------------------------- |
| `user_id`          | integer      | Primary Key, FK users table | NOT NULL, ON DELETE CASCADE |
| `site_id`          | integer      | Primary Key, FK sites table | NOT NULL, ON DELETE CASCADE |

`user_id` borra en cascada: la suscripción es dato personal sin uso estadístico, se elimina con la
cuenta (ver [RN-70.2](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos)). `site_id`
borra en cascada: sin sitio no hay suscripción posible.

### Almacenamiento de precios

Diseño completo en
[la especificación de catálogo y escaneo de precios](/docs/superpowers/specs/2026-08-22-catalogo-y-escaneo-de-precios-design.md#modelo-de-datos).
Dos tablas: la **oferta** de cada sitio con el dato crudo del scraping (`site_products`) y el
**histórico de precios**, *append-only* (`prices`).

tabla [site_products]

La oferta de un sitio para un producto, con el dato crudo del scraping intacto y el emparejamiento
con el catálogo cuando se ha resuelto.

| Nombre de atributo       | Tipo de dato  | Tipo de clave          | Constraints                  |
| ------------------------ | ------------- | ---------------------- | ---------------------------- |
| `site_product_id`        | SERIAL        | Primary Key            |                              |
| `site_id`                | integer       | FK sites table         | NOT NULL, ON DELETE RESTRICT |
| `item_id`                | integer       | FK catalog_items table | NULL, ON DELETE SET NULL     |
| `raw_name`               | varchar(200)  |                        | NOT NULL                     |
| `brand`                  | varchar(80)   |                        | NULL                         |
| `attributes`             | JSONB         |                        | NOT NULL, DEFAULT `'{}'`     |
| `net_content`            | numeric(8,3)  |                        | NULL                         |
| `unit`                   | varchar(5)    |                        | NULL                         |
| `gtin`                   | varchar(14)   |                        | NULL                         |
| `url`                    | varchar(500)  |                        | NULL                         |
| `external_id`            | varchar(100)  |                        | NULL                         |
| `match_status`           | smallint      |                        | NOT NULL                     |
| `last_seen_at`           | timestamp +TZ |                        | NOT NULL                     |
| `current_price`          | numeric(10,2) |                        | NULL                         |
| `current_price_per_unit` | numeric(10,4) |                        | NULL                         |

`site_id` con `ON DELETE RESTRICT`: borrar un sitio arrastraría su histórico de precios; retirar
una cadena tiene que ser una decisión explícita. `item_id` con `ON DELETE SET NULL`: el
emparejamiento se deshace, pero la oferta y su nombre crudo se conservan.

1. `raw_name`. Literal del nombre del producto tal como aparece en el catálogo del sitio.
2. `brand`. Marca del producto scrapeado, cuando el sitio la publica por separado.
3. `attributes`. Atributos extraídos de `raw_name` por el emparejador, en el mismo formato JSON que [catalog_terms](#catálogo-normalizado-de-productos).
4. `unit`. Unidad del formato del producto: `l`, `ml`, `g`, `kg` o `ud`.
5. `gtin`. Se guarda aunque hoy no se use: es lo que permitiría retomar en el futuro la identidad del producto entre supermercados.
6. `external_id`. Identificador del producto en el sitio de origen, cuando lo publica.
7. `match_status`. 0 pendiente de emparejar, 1 emparejado con un concepto del catálogo.
8. `current_price` y `current_price_per_unit`. Desnormalización del precio vigente, que el scraper actualiza en cada pasada. Sin ella, cada escaneo tendría que buscar el último precio de cada oferta en el histórico, que es la parte cara de la consulta.

Índices:

- `(site_id, external_id)` UNIQUE parcial, para reencontrar la fila en cada pasada de scraping sin duplicarla.
- `(item_id) WHERE match_status = 1`, que es por donde entra el escaneo de precios.
- GIN sobre `attributes`, para el filtro `attributes @> restrictivos` del escaneo. Se declara con `HasMethod("gin")` en la configuración fluida de EF Core, no a mano en la migración, o se pierde en la siguiente regeneración.

tabla [prices]

Histórico puro de precios, *append-only*. El camino de lectura no lo toca nunca: lee siempre de
`current_price` en [site_products](#almacenamiento-de-precios). Se inserta solo cuando el precio
cambia respecto al último, así la tabla es una función escalonada en vez de una copia diaria del
catálogo entero: se mantiene pequeña y sigue siendo histórico completo.

| Nombre de atributo | Tipo de dato  | Tipo de clave          | Constraints                 |
| ------------------ | ------------- | ---------------------- | --------------------------- |
| `price_id`         | SERIAL        | Primary Key            |                             |
| `site_product_id`  | integer       | FK site_products table | NOT NULL, ON DELETE CASCADE |
| `price`            | numeric(10,2) |                        | NOT NULL                    |
| `price_per_unit`   | numeric(10,4) |                        | NULL                        |
| `scraped_at`       | timestamp +TZ |                        | NOT NULL                    |

`price_per_unit` es el precio en €/l o €/kg; nulo si no se conoce el formato del producto.
`site_product_id` con `ON DELETE CASCADE`: el histórico pertenece a la oferta.

Índice `(site_product_id, scraped_at DESC)`, para recuperar el histórico de precios de una oferta
ordenado por fecha y el último precio insertado con el que comparar en cada pasada de scraping.

## Estructura de datos del plano en formato de texto

Se distribuirá y guardará en formato JSON por portabilidad.

Se parte que la creación del plano de distribución partirá de una cuadrícula en su interfaz de creación, por lo tanto su definición,    será en matriz (atributos 'posx' y 'posy' para saber desde qué posición del esquema crecen), su anchura y altura, dirección derecha y abajo (atributos 'width' y 'height' para saber cuánto crece la sección y hacia donde), con cada valor de esta un objeto (objeto JSON), que identifice que tipo de sección (atritbuto 'id') y que permita añadir productos en caso de que sea una zona de productos (atributo de valor vector 'products' en caso de que el identificador sea válido para zona de productos).

Valoramos entonces el objeto JSON como:

- id: atributo de valor numérico, por velocidad de computación, que sirve para identificar el tipo de sección del esquema con los siguientes valores.
  - 0: vacio
  - 1: entrada
  - 2: pasillo
  - 3: zona de producto
  - 4: no transitable
  - 5: zona de cobro
  - 6: baños
- posx: atributo de valor numérico que sirve para identificar la posición de la sección en la matriz, en este caso el valor N de la matriz NxM.
  - `gs-x` : valor definido por la librería GridStack para
- posy: atributo de valor numérico que sirve para identificar la posición de la sección en la matriz, en este caso el valor M de la matriz NxM.
- width: número de unidades que la sección crece hacia la derecha.
- height: número de unidades que la sección crece hacia abajo.
- products: atributo de valor vector de texto que sirve para listar los alimentos, productos, objetos encontrados en una sección 02.

Un ejemplo de objeto sería:

```JSON
[{
  "id": 0,
  "posx": 0,
  "posy": 0,
  "width": 1,
  "height": 1
}]

[{
  "id": 3,
  "posx": 1,
  "posy": 1,
  "width": 1,
  "height": 1,
  "products":["carne", "pollo"]
}]
```

Un ejemplo de un mapa sería:

```JSON
[{
  "id": 1,
  "posx": 0,
  "posy": 0,
  "width": 1,
  "height": 1
},
{
  "id": 2,
  "posx": 0,
  "posy": 1,
  "width": 1,
  "height": 1
},
{
  "id": 0,
  "posx": 0,
  "posy": 1,
  "width": 1,
  "height": 1
},
{
  "id": 3,
  "posx": 1,
  "posy": 1,
  "width": 2,
  "height": 3,
  "products":["carne", "pollo"]
}]
```

## TO-DO

- [ ] Planificar el uso de Inteligencia Artificial para recomendar recetas en función a productos de la lista de la compra.
- [ ] Planificar la creación de optimizar rutas dentro del layout de un Punto de Interés junto con una lista de la compra:
  - Desarrollar una manera de pasar un layout representado mediante la librería Gridstack.js a un formato de datos que permita la optimización de rutas. Plan preeliminar: crear un JSON a partir del layout y un grafo a partir del JSON para poder realizar las rutas.
