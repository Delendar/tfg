# Arquitectura de datos

## Fundamentos

### Sistema

En el sistema se pueden identificar los siguientes componentes a definir su estructura de datos:

- Un usuario invitado. No está registrado ni se lleva a cabo ningún tipo de registro sobre él.
- Un usuario registrado. Existe cuando se crea el registro de un usuario en la base de datos. Se registran datos sobre este usuario.
- Planos de distribución.

## Usuario (tabla USER)

Datos a guardar sobre el usuario:

1. Identificador numérico (único, autogenerado secuencial)
2. Correo electrónico (único, clave primaria)
3. Contraseña (encriptada)
4. Nombre de usuario (único)

## Planos de distribución (tabla PLAN)

Datos a guardar sobre el plano:

1. Identificador numérico (único, clave primaria, autogenerado secuencial)
2. Propietario. Usuario creador del plano y el único que puede modificarlo (single value, non-nullable)
3. JSON/Texto. El propio plano en formato de texto.

## Guardados (tabla PLAN_USER, SAVED_PLAN o nombre similar descriptivo)

Es la tabla que guardará las referencias de los planos que un usuario guarda en su cuenta, sean sus planos o otros planos de terceros que ha importado para tener a mano. Esta tabla se usará principalmente para el cargado de datos de un usuario y muestra de los planos, es decir, generalmente se usará para sacar todos los id's de los planos que ha guardado un usuario para después ser consultados.

Datos a guardar:

1. Usuario, (id única, PK, FK a [USER])
2. Plano, (id única, PK, FK a [PLAN])

## Asignaciones (tabla SHOP_PLAN o nombre similar descriptivo)

Esta tabla servirá para guardar las relaciones que existen entre puntos de venta identificados en Google Maps, ya sea por su identificador correspondiente o por una dirección física.

Datos a guardar:

1. Pano (id única, FK a [PLAN])
2. Punto de venta relacionado al plano. Hace referencia al identificador único de un punto de interés definido por la API de Google Maps conocido como `Place ID`, que es una cadena alfanumérica. (nullable para los casos que sea un punto de interés no registrado por los servidores de Google Maps)
3. Localización del punto de venta. Para guardar la dirección del punto de venta en caso de que el punto de venta no esté registrado en Google Maps. Este dato no podrá ser nulo por las siguientes razones:
   1. Si el usuario indica un POI (punto de interés de Google Maps): mediante la API será posible obtener la dirección física del punto de venta.
   2. Si el usuario NO indica un POI: el usuario ser verá obligado a propocionar la dirección física del punto de venta al que hace referencia este plano de distribución.

Para una mejor gestión de los datos, se deberá VERIFICAR por lógica de negocio que al menos 1 de los dos datos del identificador de Place ID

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
