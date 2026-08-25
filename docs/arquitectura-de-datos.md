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

Datos a guardar sobre el plano:

| Nombre de atributo  | Tipo de dato  | Tipo de clave | Constraints |
| ------------------- | ------------- | ------------- | ----------- |
| `layout_id`         | SERIAL        | Primary Key   |             |
| `owner_id`          | integer       | FK users table| NULL        |
| `layout`            | JSONB         |               |             |
| `creation_date`     | timestamp +TZ |               | NOT NULL    |
| `update_date`       | timestamp +TZ |               |             |
| `is_active`         | bool          |               | NOT NULL    |
| `is_draft`          | bool          |               | NOT NULL    |

1. `layout_id`. Tipo de dato: serial. Identificador numérico. (PK)
2. `owner_id` Tipo de dato: int. Propietario. Usuario creador del plano y el único que puede modificarlo. FK a [users](#usuario) con `ON DELETE SET NULL`. Admite NULL porque al borrarse una cuenta el plano se anonimiza en vez de eliminarse: otros usuarios pueden tenerlo importado en su biblioteca y perderían el plano. Un plano con `owner_id` NULL no lo puede modificar nadie. Ver [RN-70.2](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).
3. `layout`. Tipo de dato: JSONB. El propio plano en formato de texto almacenado en binario. Este tipo de dato permite un almacenamiento más eficiente en disco, mayor velocidad a la hora de recuperarlo de base de datos y a futuro permite la indexación de campos dentro del mismo JSON si fuera necesario.
4. `creation_date`. Tipo de dato: timestamp with time zone. Fecha de creación. Creación de la entrada en la base de datos con la que poder liberar espacio en caso de que sea un plano inactivo (`is_active`=FALSE) y la fecha de creación sea de hace más de un día.
5. `update_date`. Tipo de dato: timestamp with time zone. Fecha de la última actualización.
6. `is_active`. Tipo de dato: bool. Con la dinámica "ID First" a la hora de crear un plano y permitir el autoguardado es un BOOL que sirve para indicar si el plano ha llegado a ser un plano para ser guardado o si se borrará en caso de no ser guardado.
7. `is_draft`. Tipo de dato: bool. Default a false. Servirá para indicar si un layout todavía está en proceso de creación por el usuario. Hasta que el usuario no indique explicitamente mediante la interfaz que no es un draft (esta terminado) no será accesible para otros usuarios, previene que aparezcan layouts sin terminar.

Más allá de las funciones básicas CRUD, se especifican otras queries útiles:
Query 1 - Recuperar todos los planos pertenecientes a un usuario.
Query 2 - Recuperar todos los planos inactivos y con fecha de creación más antigua de un día (`is_active`=FALSE & `creation_date`+1DAY<Now())

## Guardados

tabla [user_layouts]

Es la tabla que guardará las referencias de los planos que un usuario guarda en su cuenta, sean sus planos o otros planos de terceros que ha importado para tener a mano. Esta tabla se usará principalmente para el cargado de datos de un usuario y muestra de los planos, es decir, generalmente se usará para sacar todos los id's de los planos que ha guardado un usuario para después ser consultados.

Datos a guardar:

1. `user_id`. Tipo de dato: int. Usuario, (id única, PK, FK a [user](#usuario))
2. `layout_id`. Tipo de dato: int. Plano, (id única, PK, FK a [layout](#planos-de-distribución))

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar todos los planos guardados en el perfil de un usuario. (Útil para cuando el usuario acceda al apartado de 'Mis Planos')

## Point of Interest

Se usa POI (point of interest) para referirse a los lugares asignados que pueden tener relacionados un layout. Sinonimos: Point of Sale, Point of Interest, PoS, salepoint, place.

tabla [poi]

1. `poi_id`. Tipo de dato: serial. PK, clave primaria.
2. `place_id`. Tipo de dato: varchar(100). Preferible su existencia. Punto de venta relacionado al plano. Hace referencia al identificador único de un punto de interés definido por la API de Google Maps conocido como `Place ID`, que es una cadena alfanumérica. (nullable para los casos que sea un punto de interés no registrado por los servidores de Google Maps).
3. `full_address`. Tipo de dato: varchar(200). Para guardar la dirección del punto de venta en caso de que el punto de venta no esté registrado en Google Maps. Este dato podrá ser nulo por las siguientes razones:
   1. Si el usuario indica un POI (punto de interés de Google Maps): mediante la API será posible obtener la dirección física del punto de ventaen la mayoria de los casos pero no obligatoriamente todos.
4. `street_name`. Tipo de dato: varchar(100). Nombre de la calle. NULLABLE.
5. `street_number`. Tipo de dato: smallint. Numero de portal del lugar en la calle. NULLABLE.
6. `apartment`. Tipo de dato: varchar(20). El piso si fuera necesario. NULLABLE.
7. `city_locality`. Tipo de dato: varchar(20). La ciudad/localidad de la dirección. NULLABLE.
8. `state_province`. Tipo de dato: varchar(20). La provincia de la dirección. NULLABLE.
9. `postal_code`. Tipo de dato: smallint. Código postal.

Se prevendrá que haya entradas en la tabla [poi] vacías obligatoriamente exigiendo al usuario que si no localiza ningún POI en un mapa embebido en Google Maps necesitará poner una dirección a mano. Como mínimos indispensables no se implementarán parseos automáticos de direcciones sino que al usuario se le pedirán los datos en campos separados y se guardarán juntos en `full_address`, tampoco se implementarán normalizadores de direcciones ni verificaciones con servicios externos si son direcciones reales.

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

tabla [place_layouts] siguiento la denominación `Place ID` de la api de Google Maps

Esta tabla servirá para guardar las relaciones que existen entre puntos de venta identificados en Google Maps, ya sea por su identificador correspondiente o por una dirección física.

Datos a guardar:

1. `place_layout_id`. Tipo de dato: serial. Principalmente para su uso en la verifiación de si un plano ha sido ya votado o no por un usuario.
2. `layout_id`. Tipo de dato: int. Identificador de plano (id única, FK a [layout](#planos-de-distribución))
3. `poi_id`. Tipo de dato: int. FK para [poi](#point-of-interest).
4. `num_upvotes`. Tipo de dato: smallint(int2). Número de upvotes otorgados por los usuarios para ofrecer una forma rápida y visual de los planos mejor valorados.

Por decisiones de velocidad para consultar se crearan indexados a los siguientes campos:

- `place_id`. Para su rápida recuperación cuando un usuario quiera ver los layouts registrados para un punto de interés.

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar todos los planos de un POI. (Útil para que un usuario pueda recuperar todos los posibles Layouts guardados que pueda tener el sistema sobre un POI)
Datos entrantes: `PlaceID` | Localización del punto de venta
Datos salientes: lista de items con su `layout_id`, `place_address` y `num_upvotes`.

## Upvotes

Tabla [upvotes] de principal uso lectura ya que es más probable que no se realice la acción de upvote tanto como la lectura de si un usuario ha votado. Al usar específicamente el layout asignado a un POI exacto permite que los usuarios valoren un layout en base a lo útil que es con respecto al POI asignado y no en general ya que un layout puede tener varios POIs asignados pero en unos ser más precisos que en otros.

Datos a guardar:

1. `place_layout_id`. Tipo de dato: int. PK. FK a [place_layouts](#point-of-interest-layouts) Identificador que relacciona un layout con su POI.
2. `user_id`. Tipo de dato: int. PK. FK a [`users`](#usuario) con `ON DELETE CASCADE`. Identificador que indica qué usuario ya ha hecho upvote. A diferencia de las listas y los planos, el upvote se elimina con la cuenta: es una opinión atribuida a una persona, no un dato agregado que se pueda conservar sin autor. La valoración del par plano-POI baja en consecuencia. Ver [RN-70.2](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).

Queries útiles más allá de los básicos CRUD:
Query 1 - Mirar si existe una entrada para un `user_id` y `place_layout_id`.
Datos entrantes: `user_id` & `place_layout_id`
Datos salientes: `user_id` | void
Query 2 - Recuperar todos los `place_layout_id` a los que un usuario le ha dado upvote.
Datos entrantes: `user_id`
Datos salientes: lista de `place_layout_id`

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
