# Arquitectura de datos

## Fundamentos

### Sistema

En el sistema se pueden identificar los siguientes componentes a definir su estructura de datos:

- Un usuario invitado. No está registrado ni se lleva a cabo ningún tipo de registro sobre él.
- Un usuario registrado. Existe cuando se crea el registro de un usuario en la base de datos. Se registran datos sobre este usuario.
- Planos de distribución.

## Usuario

tabla USER

Datos a guardar sobre el usuario:

1. `UserID`. Identificador numérico (único, autogenerado secuencial)
2. `Correo` electrónico (único, clave primaria)
3. `Contraseña` (encriptada)
4. `Nombre de usuario` (único)

Se especifican las funciones CRUD que se deben de implementar para el correcto funcionamiento del sistema.

Función 1 - Crear un usuario.
Datos entrantes: nombre de usuario & correo & contraseña.
Datos salientes: void.
Función 2 - Recuperar `UserID`.
Datos proporcionaods: correo | nombre de usuario
Datos salientes: `UserID`
Función 3 - Recuperar datos de usuario.
Datos proporcionados: `UserID` | correo | nombre de usuario.
Datos salientes: nombre de usuario & correo electrónico.
Función 4 - Actualizar contraseña.
Datos proporcionados: contraseña.
Datos salientes: void.

## Planos de distribución

tabla LAYOUTS, PLAN o nombre similar...

Datos a guardar sobre el plano:

1. `LayoutID`. Identificador numérico (único, clave primaria, autogenerado secuencial)
2. `OwnerID`Propietario. Usuario creador del plano y el único que puede modificarlo (single value, non-nullable). FK a [USER](#usuario-tabla-user)
3. `Layout` JSON/Texto. El propio plano en formato de texto.
4. `CreationDate`. Fecha de creación. Creación de la entrada en la base de datos con la que poder liberar espacio en caso de que sea un plano inactivo (`IsActive`=FALSE) y la fecha de creación sea de hace más de un día.
5. `UpdateDate`. Fecha de la última actualización.
6. `IsActive`. Con la dinámica "ID First" a la hora de crear un plano y permitir el autoguardado es un BOOL que sirve para indicar si el plano ha llegado a ser un plano para ser guardado o si se borrará en caso de no ser guardado.

Más allá de las funciones básicas CRUD, se especifican otras queries útiles:
Query 1 - Recuperar todos los planos pertenecientes a un usuario.
Query 2 - Recuperar todos los planos inactivos y con fecha de creación más antigua de un día (`IsActive`=FALSE & `CreationDate`+1DAY<Now())

## Guardados

tabla USER_LAYOUTS, PLAN_USER, SAVED_PLAN o nombre similar descriptivo

Es la tabla que guardará las referencias de los planos que un usuario guarda en su cuenta, sean sus planos o otros planos de terceros que ha importado para tener a mano. Esta tabla se usará principalmente para el cargado de datos de un usuario y muestra de los planos, es decir, generalmente se usará para sacar todos los id's de los planos que ha guardado un usuario para después ser consultados.

Datos a guardar:

1. `UserID`. Usuario, (id única, PK, FK a [USER](#usuario))
2. `LayoutID`. Plano, (id única, PK, FK a [LAYOUT](#planos-de-distribución))

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar todos los planos guardados en el perfil de un usuario. (Útil para cuando el usuario acceda al apartado de 'Mis Planos')

## Point of Interest Layouts

tabla POI_LAYOUT, SHOP_LAYOUT, SHOP_PLAN o nombre similar descriptivo

Esta tabla servirá para guardar las relaciones que existen entre puntos de venta identificados en Google Maps, ya sea por su identificador correspondiente o por una dirección física.

Datos a guardar:

1. `POILayoutID`, identificador único autogenerado. Principalmente para su uso en la verifiación de si un plano ha sido ya votado o no por un usuario.
2. `LayoutID`. Identificador de plano (id única, FK a [LAYOUT](#planos-de-distribución))
3. `PlaceID`. Punto de venta relacionado al plano. Hace referencia al identificador único de un punto de interés definido por la API de Google Maps conocido como `Place ID`, que es una cadena alfanumérica. (nullable para los casos que sea un punto de interés no registrado por los servidores de Google Maps)
4. `Localización del POI`. Para guardar la dirección del punto de venta en caso de que el punto de venta no esté registrado en Google Maps. Este dato no podrá ser nulo por las siguientes razones:
   1. Si el usuario indica un POI (punto de interés de Google Maps): mediante la API será posible obtener la dirección física del punto de venta.
   2. Si el usuario NO indica un POI: el usuario ser verá obligado a propocionar la dirección física del punto de venta al que hace referencia este plano de distribución.
5. `NumUpvotes`. Número de upvotes otorgados por los usuarios para ofrecer una forma rápida y visual de los planos mejor valorados.

Queries útiles más allá de los básicos CRUD:
Query 1 - Recuperar todos los planos de un POI. (Útil para que un usuario pueda recuperar todos los posibles Layouts guardados que pueda tener el sistema sobre un POI)
Datos entrantes: `PlaceID` | Localización del punto de venta
Datos salientes: lista de items con su `LayoutID`, `Localización del POI` y `NumUpvotes`.

## Upvotes

Tabla de principal uso lectura ya que es más probable que no se realice la acción de upvote tanto como la lectura de si un usuario ha votado.

Datos a guardar:

1. `POILayoutID`, PK. FK a [`POI_LAYOUT`](#point-of-interest-layouts) Identificador que relacciona un layout con su POI.
2. `UserID`, PK. FK a [`USER`](#usuario) Identificador que indica qué usuario ya ha hecho upvote.

Queries útiles más allá de los básicos CRUD:
Query 1 - Mirar si existe una entrada para un `UserID` y `POILayoutID`.
Datos entrantes: `UserID` & `POILayoutID`
Datos salientes: `UserID` | void
Query 2 - Recuperar todos los `POILayoutID` a los que un usuario le ha dado upvote.
Datos entrantes: `UserID`
Datos salientes: lista de `POILayoutID`

## Sistema de recomendación por co-ocurrencia

### Normalización de productos

tabla CatalogItem

Lista para normalizar los productos para consecuente uso estadístico en el sistema de recomendaciones. Esta tabla será solo de lectura ya que los elementos se añadirán desde el sistema, el usuario no tendrá acceso a añadir productos nuevos.

Datos a guardar:

1. `ItemID`. Identificador único autogenerado
2. `Name`. Nombre de producto.

## Listas de la compra

tabla ShoppingList

Lista para guardar las listas de la compra de los ususarios

Datos a guardar:

1. `ListID`. PK Identificador único autogenerado
2. `UserID`. FK a [USER](#usuario)

tabla ShoppingListItem

Lista para guardar los productos de cada item de una lista de la compra

Datos a guardar:

1. `ListID`. PK, FK a [ShoppingList](#listas-de-la-compra)
2. `ItemID`. PK, FK a [CatalogItem](#normalización-de-productos)

### Estructura de datos del plano en formato de texto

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
