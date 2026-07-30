# Arquitectura de datos

## Naming conventions

Naming conventions according to PostgreSQL naming convertions. More at [PostgreSQL Naming Conventions](https://www.geeksforgeeks.org/postgresql/postgresql-naming-conventions/)

## Fundamentos

### Sistema

En el sistema se pueden identificar los siguientes componentes a definir su estructura de datos:

- Un usuario invitado. No está registrado ni se lleva a cabo ningún tipo de registro sobre él.
- Un usuario registrado. Existe cuando se crea el registro de un usuario en la base de datos. Se registran datos sobre este usuario.
- Planos de distribución.

## Usuario

tabla [users]

Datos a guardar sobre el usuario:

1. `user_id`. Identificador numérico (único, autogenerado secuencial)
2. `email` electrónico (único, clave primaria)
3. `password` (encriptada)
4. `username` (único)

Se especifican las funciones CRUD que se deben de implementar para el correcto funcionamiento del sistema.

Función 1 - Crear un usuario.
Datos entrantes: `username` & `email` & `password`.
Datos salientes: void.
Función 2 - Recuperar `user_id`.
Datos proporcionaods: `email` | `username`
Datos salientes: `user_id`
Función 3 - Recuperar datos de usuario.
Datos proporcionados: `user_id` | `email` | `username`.
Datos salientes: `username` & `email`.
Función 4 - Actualizar contraseña.
Datos proporcionados: `password`.
Datos salientes: void.

## Planos de distribución

tabla [layouts], [plans] o nombre similar...

Datos a guardar sobre el plano:

1. `layout_id`. Identificador numérico (único, clave primaria, autogenerado secuencial)
2. `owner_id`Propietario. Usuario creador del plano y el único que puede modificarlo (single value, non-nullable). FK a [USER](#usuario-tabla-user)
3. `layout` JSON/Texto. El propio plano en formato de texto.
4. `creation_date`. Fecha de creación. Creación de la entrada en la base de datos con la que poder liberar espacio en caso de que sea un plano inactivo (`is_active`=FALSE) y la fecha de creación sea de hace más de un día.
5. `update_date`. Fecha de la última actualización.
6. `is_active`. Con la dinámica "ID First" a la hora de crear un plano y permitir el autoguardado es un BOOL que sirve para indicar si el plano ha llegado a ser un plano para ser guardado o si se borrará en caso de no ser guardado.

Más allá de las funciones básicas CRUD, se especifican otras queries útiles:
Query 1 - Recuperar todos los planos pertenecientes a un usuario.
Query 2 - Recuperar todos los planos inactivos y con fecha de creación más antigua de un día (`is_active`=FALSE & `creation_date`+1DAY<Now())

## Guardados

tabla [user_layouts], [plan_user], [saved_layouts] o nombre similar descriptivo

Es la tabla que guardará las referencias de los planos que un usuario guarda en su cuenta, sean sus planos o otros planos de terceros que ha importado para tener a mano. Esta tabla se usará principalmente para el cargado de datos de un usuario y muestra de los planos, es decir, generalmente se usará para sacar todos los id's de los planos que ha guardado un usuario para después ser consultados.

Datos a guardar:

1. `user_id`. Usuario, (id única, PK, FK a [user](#usuario))
2. `layout_id`. Plano, (id única, PK, FK a [layout](#planos-de-distribución))

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar todos los planos guardados en el perfil de un usuario. (Útil para cuando el usuario acceda al apartado de 'Mis Planos')

## Point of Interest Layouts

tabla [poi_layout], [shop_layout], [shop_plan] o nombre similar descriptivo

Esta tabla servirá para guardar las relaciones que existen entre puntos de venta identificados en Google Maps, ya sea por su identificador correspondiente o por una dirección física.

Datos a guardar:

1. `poi_layout_id`, identificador único autogenerado. Principalmente para su uso en la verifiación de si un plano ha sido ya votado o no por un usuario.
2. `layout_id`. Identificador de plano (id única, FK a [layout](#planos-de-distribución))
3. `place_id`. Punto de venta relacionado al plano. Hace referencia al identificador único de un punto de interés definido por la API de Google Maps conocido como `Place ID`, que es una cadena alfanumérica. (nullable para los casos que sea un punto de interés no registrado por los servidores de Google Maps)
4. `poi_address`. Para guardar la dirección del punto de venta en caso de que el punto de venta no esté registrado en Google Maps. Este dato no podrá ser nulo por las siguientes razones:
   1. Si el usuario indica un POI (punto de interés de Google Maps): mediante la API será posible obtener la dirección física del punto de venta.
   2. Si el usuario NO indica un POI: el usuario ser verá obligado a propocionar la dirección física del punto de venta al que hace referencia este plano de distribución.
5. `num_upvotes`. Número de upvotes otorgados por los usuarios para ofrecer una forma rápida y visual de los planos mejor valorados.

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar todos los planos de un POI. (Útil para que un usuario pueda recuperar todos los posibles Layouts guardados que pueda tener el sistema sobre un POI)
Datos entrantes: `PlaceID` | Localización del punto de venta
Datos salientes: lista de items con su `layout_id`, `Localización del poi_address` y `num_upvotes`.

## Upvotes

Tabla [upvotes] de principal uso lectura ya que es más probable que no se realice la acción de upvote tanto como la lectura de si un usuario ha votado.

Datos a guardar:

1. `poi_layout_id`, PK. FK a [poi_layouts](#point-of-interest-layouts) Identificador que relacciona un layout con su POI.
2. `user_id`, PK. FK a [`users`](#usuario) Identificador que indica qué usuario ya ha hecho upvote.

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

1. `item_id`. Identificador único autogenerado
2. `name`. Nombre de producto.

## Listas de la compra

tabla [shopping_list]

Lista para guardar las listas de la compra de los ususarios

Datos a guardar:

1. `list_id`. PK Identificador único autogenerado
2. `user_id`. FK a [user](#usuario)

tabla [shopping_list_item]

Lista para guardar los productos de cada item de una lista de la compra

Datos a guardar:

1. `list_id`. PK, FK a [shopping_list](#listas-de-la-compra)
2. `item_id`. PK, FK a [catalog_item](#normalización-de-productos)

## Web Scraping

### Centros compatibles

tabla [sites], [scraping_sites], [scrap_sites] o algo por el estilo

Datos a guardar:

1. `site_id`. PK. Identificador autogenerado único.
2. `name`. Nombre de la página, sitio web.
3. `brand`. Nombre de la marca del sitio de scraping.
4. `catalog_url`. URL del catálogo a hacer web scraping.

### Almacenamiento de precios

tabla PRODUCT_PRICE, PRICE, PRODUCT_STATS o algo por el estilo

Datos a guardar:

1. `item_price_id`. PK. Identificador único autogenerado.
2. `site_id`. FK a [sites](#centros-compatibles)
3. `item_id`. FK a [items_catalog](#normalización-de-productos)
4. `price`. Precio del item a última actualización.
5. `update_date`. Fecha de la última actualización de precio.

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

### TO-DO

- [ ] Planificar el uso de Inteligencia Artificial para recomendar recetas en función a productos de la lista de la compra.
- [ ] Planificar la creación de optimizar rutas dentro del layout de un Punto de Interés junto con una lista de la compra:
  - Desarrollar una manera de pasar un layout representado mediante la librería Gridstack.js a un formato de datos que permita la optimización de rutas. Plan preeliminar: crear un JSON a partir del layout y un grafo a partir del JSON para poder realizar las rutas.
- [ ] Planificar el web scraping para conseguir información de productos y sus precios en catálogos online y recomendar marcas de Puntos de Interés específicos al usuario para su compra.
