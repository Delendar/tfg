# Arquitectura de datos

## Naming conventions

Naming conventions according to PostgreSQL naming convertions. More at [PostgreSQL Naming Conventions](https://www.geeksforgeeks.org/postgresql/postgresql-naming-conventions/)

## Fundamentos

### Sistema

En el sistema se pueden identificar los siguientes componentes a definir su estructura de datos:

- Un usuario invitado. No está registrado ni se lleva a cabo ningún tipo de registro sobre él.
- Un usuario registrado. Existe cuando se crea el registro de un usuario en la base de datos. Se registran datos sobre este usuario.
- Planos de distribución.

## Sesion JWT

tabla [sessions]

| Nombre de atributo  | Tipo de dato  | Tipo de clave | Constraints |
| ------------------  | ------------  | ------------- | ----------- |
| `token_id`          | SERIAL        | Primary Key   |             |
| `user_id`           | integer       | FK users table| NOT NULL    |
| `token_hash`        | varchar(200)  |               | NOT NULL    |
| `expires_at`        | timestamp +TZ |               | NOT NULL    |
| `revoked_at`        | timestamp +TZ |               |             |

Indices en:

- `user_id` para revocar todos los tokens en borrado de cuenta.
- `token_hash` para recuperar rápido los tokens a la hora de refrescar su expiración.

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

tabla [layouts], [plans] o nombre similar...

Datos a guardar sobre el plano:

| Nombre de atributo  | Tipo de dato  | Tipo de clave | Constraints |
| ------------------- | ------------- | ------------- | ----------- |
| `layout_id`         | SERIAL        | Primary Key   |             |
| `owner_id`          | integer       | FK users table| NULL        |
| `layout`            | JSONB         |               |             |
| `creation_date`     | timestamp +TZ |               | NOT NULL    |
| `update_date`       | timestamp +TZ |               |             |
| `is_active`         | bool          |               | NOT NULL    |

1. `layout_id`. Tipo de dato: serial. Identificador numérico. (PK)
2. `owner_id` Tipo de dato: int. Propietario. Usuario creador del plano y el único que puede modificarlo. FK a [users](#usuario) con `ON DELETE SET NULL`. Admite NULL porque al borrarse una cuenta el plano se anonimiza en vez de eliminarse: otros usuarios pueden tenerlo importado en su biblioteca y perderían el plano. Un plano con `owner_id` NULL no lo puede modificar nadie. Ver [RN-70.2](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).
3. `layout`. Tipo de dato: JSONB. El propio plano en formato de texto almacenado en binario. Este tipo de dato permite un almacenamiento más eficiente en disco, mayor velocidad a la hora de recuperarlo de base de datos y a futuro permite la indexación de campos dentro del mismo JSON si fuera necesario.
4. `creation_date`. Tipo de dato: timestamp with time zone. Fecha de creación. Creación de la entrada en la base de datos con la que poder liberar espacio en caso de que sea un plano inactivo (`is_active`=FALSE) y la fecha de creación sea de hace más de un día.
5. `update_date`. Tipo de dato: timestamp with time zone. Fecha de la última actualización.
6. `is_active`. Tipo de dato: bool. Con la dinámica "ID First" a la hora de crear un plano y permitir el autoguardado es un BOOL que sirve para indicar si el plano ha llegado a ser un plano para ser guardado o si se borrará en caso de no ser guardado.

Más allá de las funciones básicas CRUD, se especifican otras queries útiles:
Query 1 - Recuperar todos los planos pertenecientes a un usuario.
Query 2 - Recuperar todos los planos inactivos y con fecha de creación más antigua de un día (`is_active`=FALSE & `creation_date`+1DAY<Now())

## Guardados

tabla [user_layouts], [plan_user], [saved_layouts] o nombre similar descriptivo

Es la tabla que guardará las referencias de los planos que un usuario guarda en su cuenta, sean sus planos o otros planos de terceros que ha importado para tener a mano. Esta tabla se usará principalmente para el cargado de datos de un usuario y muestra de los planos, es decir, generalmente se usará para sacar todos los id's de los planos que ha guardado un usuario para después ser consultados.

Datos a guardar:

1. `user_id`. Tipo de dato: int. Usuario, (id única, PK, FK a [user](#usuario))
2. `layout_id`. Tipo de dato: int. Plano, (id única, PK, FK a [layout](#planos-de-distribución))

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar todos los planos guardados en el perfil de un usuario. (Útil para cuando el usuario acceda al apartado de 'Mis Planos')

## Point of Interest Layouts

tabla [poi_layout], [shop_layout], [shop_plan] o nombre similar descriptivo

Esta tabla servirá para guardar las relaciones que existen entre puntos de venta identificados en Google Maps, ya sea por su identificador correspondiente o por una dirección física.

Datos a guardar:

1. `poi_layout_id`. Tipo de dato: serial. Principalmente para su uso en la verifiación de si un plano ha sido ya votado o no por un usuario.
2. `layout_id`. Tipo de dato: int. Identificador de plano (id única, FK a [layout](#planos-de-distribución))
3. `place_id`. Tipo de dato: varchar(100). Punto de venta relacionado al plano. Hace referencia al identificador único de un punto de interés definido por la API de Google Maps conocido como `Place ID`, que es una cadena alfanumérica. (nullable para los casos que sea un punto de interés no registrado por los servidores de Google Maps).
4. `poi_address`. Tipo de dato: varchar(200). Para guardar la dirección del punto de venta en caso de que el punto de venta no esté registrado en Google Maps. Este dato no podrá ser nulo por las siguientes razones:
   1. Si el usuario indica un POI (punto de interés de Google Maps): mediante la API será posible obtener la dirección física del punto de venta.
   2. Si el usuario NO indica un POI: el usuario ser verá obligado a propocionar la dirección física del punto de venta al que hace referencia este plano de distribución.
5. `num_upvotes`. Tipo de dato: smallint(int2). Número de upvotes otorgados por los usuarios para ofrecer una forma rápida y visual de los planos mejor valorados.

Por decisiones de velocidad para consultar se crearan indexados a los siguientes campos:

- `place_id`. Para su rápida recuperación cuando un usuario quiera ver los layouts registrados para un punto de interés.

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar todos los planos de un POI. (Útil para que un usuario pueda recuperar todos los posibles Layouts guardados que pueda tener el sistema sobre un POI)
Datos entrantes: `PlaceID` | Localización del punto de venta
Datos salientes: lista de items con su `layout_id`, `poi_address` y `num_upvotes`.

## Upvotes

Tabla [upvotes] de principal uso lectura ya que es más probable que no se realice la acción de upvote tanto como la lectura de si un usuario ha votado. Al usar específicamente el layout asignado a un POI exacto permite que los usuarios valoren un layout en base a lo útil que es con respecto al POI asignado y no en general ya que un layout puede tener varios POIs asignados pero en unos ser más precisos que en otros.

Datos a guardar:

1. `poi_layout_id`. Tipo de dato: int. PK. FK a [poi_layouts](#point-of-interest-layouts) Identificador que relacciona un layout con su POI.
2. `user_id`. Tipo de dato: int. PK. FK a [`users`](#usuario) con `ON DELETE CASCADE`. Identificador que indica qué usuario ya ha hecho upvote. A diferencia de las listas y los planos, el upvote se elimina con la cuenta: es una opinión atribuida a una persona, no un dato agregado que se pueda conservar sin autor. La valoración del par plano-POI baja en consecuencia. Ver [RN-70.2](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).

Queries útiles más allá de los básicos CRUD:
Query 1 - Mirar si existe una entrada para un `user_id` y `poi_layout_id`.
Datos entrantes: `user_id` & `poi_layout_id`
Datos salientes: `user_id` | void
Query 2 - Recuperar todos los `poi_layout_id` a los que un usuario le ha dado upvote.
Datos entrantes: `user_id`
Datos salientes: lista de `poi_layout_id`

## Sistema de recomendación por co-ocurrencia

### Normalización de productos

tabla [catalog_items]

Lista para normalizar los productos para consecuente uso estadístico en el sistema de recomendaciones. Esta tabla será solo de lectura ya que los elementos se añadirán desde el sistema, el usuario no tendrá acceso a añadir productos nuevos.

Datos a guardar:

1. `item_id`. Tipo de dato: serial. Identificador único
2. `name`. Tipo de dato: varchar(100). Nombre de producto. NOT NULL, UNIQUE.

## Listas de la compra

tabla [shopping_list]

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

tabla [shopping_list_item]

Lista para guardar los productos de cada item de una lista de la compra

Datos a guardar:

1. `list_id`. Tipo de dato: serial. PK, FK a [shopping_list](#listas-de-la-compra) con `ON DELETE CASCADE`, para que los items acompañen a la lista cuando esta se elimina físicamente ([RN-70.3](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos)).
2. `item_id`. Tipo de dato: serial. PK, FK a [catalog_item](#normalización-de-productos)
3. `quantity`. Tipo de dato: smallint(int2). Cantidad del ítem. DEFAULT VALUE 1, not-null constraint. En la lógica de negocio a la hora de registrar productos en una lista de la compra se especificará que pueda entrar por parámetro el número de cantidades, si no se indica entonces se añadirá con valor default a 1.
4. `is_bought`. Tipo de dato: bool. Indica si el usuario ya ha marcado el producto como comprado. La lista de la compra se presenta como una lista de casillas: sin marcar es `is_bought`=FALSE (pendiente) y marcada es `is_bought`=TRUE (comprado). NOT NULL, DEFAULT A FALSE.

   Antes se llamaba `is_active` con la polaridad invertida. Se renombró porque `is_active` significa cosas distintas en tres tablas —en [shopping_list](#listas-de-la-compra) es «no borrada» y en [layouts](#planos-de-distribución) es «llegó a guardarse»— y porque aquí no describe un estado de la fila sino un hecho del mundo.

   Es además el atributo que alimenta al recomendador: la co-ocurrencia se calcula sobre productos **comprados** juntos, no sobre productos listados juntos.

Queries útiles:
Query 1 - Recuperar todos los items pendientes de una lista (`is_bought`=FALSE). JOIN [catalog_items](#normalización-de-productos)
Datos entrantes: `list_id`
Datos salientes, múltiples: `item_id` & [item]`name` & `quantity`
Query 2 - Recuperar todos los items comprados de una lista (`is_bought`=TRUE). JOIN [catalog_items](#normalización-de-productos)
Datos entrantes: `list_id`
Datos salientes, múltiples: `item_id` & [item]`name` & `quantity`

## Web Scraping

### Centros compatibles

tabla [sites], [scraping_sites], [scrap_sites] o algo por el estilo

Datos a guardar:

1. `site_id`. Tipo de dato: serial. PK. Identificador autogenerado único. (único)
2. `name`. Tipo de dato: varchar(100). Nombre de la página, sitio web.
3. `brand`. Tipo de dato: varchar(50). Nombre de la marca del sitio de scraping.
4. `catalog_url`. Tipo de dato: varchar(500). URL del catálogo a hacer web scraping. (único)

Queries útiles:
Query 1 - Recuperar url de scraping
Datos entrantes: `site_id` | `name` | `brand`
Datos salientes: `catalog_url`

### Almacenamiento de precios

tabla PRODUCT_PRICE, PRICE, PRODUCT_STATS o algo por el estilo

Datos a guardar:

1. `item_price_id`. Tipo de dato: serial. PK. Identificador único.
2. `site_id`. Tipo de dato: int. FK a [sites](#centros-compatibles)
3. `item_id`. Tipo de dato: int. FK a [items_catalog](#normalización-de-productos)
4. `item_name`. Tipo de dato: varchar(100). Nombre del producto scrapeado.
5. `item_brand`. Tipo de dato: varchar(50). Nombre de la marca del producto scrapeado.
6. `price`. Tipo de dato: numeric(10,2). Precio del item a última actualización.
7. `price_date`. Tipo de dato: timestamp with time zone. Permite ejecutar el web scraping en horarios automatizados y guardar la fecha, timestamp se compara de forma más eficiente al buscar las últimas actualizaciones de precios y es el mejor para ahorrar espacio. Fecha de la última actualización de precio.

Queries útiles:
Query 1 - Búsqueda de precios por centro de venta y producto.
Datos entrantes: `site_id` & `item_id`
Datos salientes: `price` & `price_date`

#### Dudas

Mejor no eliminar los registros o actualizar los registros sino crear nuevos para poder tener una mejor base para estadísticas y muestreo de datos en un futuro?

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
- [ ] Planificar el web scraping para conseguir información de productos y sus precios en catálogos online y recomendar marcas de Puntos de Interés específicos al usuario para su compra.
