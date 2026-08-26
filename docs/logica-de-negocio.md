# Reglas de negocio

## RN-10 Validaciones de datos de usuario

### 10.1 Validación de unicidad de nombre de usuario

**ID**: RN-10.1
**Nombre**: Validación de unicidad de nombre de usuario.
**Categoría**: Cuentas de usuario.
**Descripción**: Define las condiciones de validación para que un nombre de usuario sea válido a la hora de crear una nueva cuenta o modificar el nombre de usuario existente de la cuenta de un usuario ya registrado.

**Condiciones de validación**:
Para que el sistema devuelva como `VALIDO`, se han de comprobar que se cumplan todas las siguientes sentencias:

1. El `username` proporcionado por el usuario no debe de existir previamente en la tabla `users` ignorando mayúsculas y minúsculas.

**Acciones del sistema (salidas)**:

- Si se cumple la condición el sistema devuelve `VALID`.
- Si no se cumple la condición el sistema devuelve `ERROR_USER_ALREADY_EXISTS`.

**Trazabilidad**:

- `CU-01`: Registrar un nuevo usuario.

### 10.2 Validación de unicidad de correo electrónico

**ID**: RN-10.2
**Nombre**: Validación de unicidad de correo electrónico.
**Categoría**: Cuentas de usuario.
**Descripción**: Define la condición de validación para que un correo electrónico sea válido como registrado a una cuenta de usuario de un cliente.

**Condiciones de validación**:

1. El correo electrónico proporcionado por el usuario no debe de existir previamente en la tabla `users` ya sea con estado "Activo" o "Pendiente de verificación".

**Acciones del sistema (salidas)**:

- Si se cumple la condición el sistema devuelve `VALID`.
- Si no se cumple la condición el sistema devuelve `ERROR_EMAIL_ALREADY_EXISTS`.

**Trazabilidad**:

- `CU-01`: Registrar un nuevo usuario.

### 10.3 Validación de formato del correo electrónico

**ID**: RN-10.3
**Nombre**: Validación de formato del correo electrónico.
**Categoría**: Cuentas de usuario.
**Descripción**: Define la condición de validaci on para que un correo electrónico sea válido en función a su sintaxis.

**Condiciones de validación**:

1. El campo email debe cumplir con el estándar RFC 5322: contener un "@", no tener espacios y tener un dominio válido.

**Acciones del sistema (salidas)**:

- Si se cumple la condición el sistema devuelve `VALID`.
- Si no se cumple la condición el sistema devuelve `ERROR_EMAIL_INVALID`.

**Trazabilidad**:

- `CU-01`: Registrar un nuevo usuario.

## RN-20 Proceso de Autenticación

### 20.1 Validación de integridad de correo y contraseña

**ID**: RN-20.1
**Nombre**: Validación de integridad de correo y contraseña.
**Categoría**: Cuentas de usuario.
**Descripción**: El correo y contraseña proporcionados deben de no estar vacíos y el correo seguir las regla [RN 10.3](#rn-10-validaciones-de-datos-de-usuario)

**Condiciones de validación**:

1. El correo electrónico no debe estar vacío.
2. El correo electrónico debe adecuarse a la regla [RN 10.3](#rn-10-validaciones-de-datos-de-usuario).
3. La contraseña no debe estar vacía.

**Acciones del sistema**:

- Si la 1. no se cumple el sistema devuelve `ERROR_EMAIL_VOID`.
- Si la 3. no se cumple el sistema devuelve `ERROR_PASSWORD_VOID`.

**Trazabilidad**:

- `CU-02`: Iniciar sesión.

### 20.2 Coincidencia de credenciales

**ID**: RN-20.2
**Nombre**: Coincidencia de credenciales.
**Categoría**: Cuentas de usuario.
**Descripción**: El correo y la contraseña proporcionados deben de estar presentes en la tabla `users` y coincidir en valor en la misma entrada.

**Condiciones de validación**:

1. El correo proporcionado debe de poder recuperarse de la base de datos (existe).
2. La contraseña proporcionada y encriptada debe de tener el mismo valor que la contraseña encriptada recuperada de base de datos relacionada al correo recuperado de la base de datos. Siguiendo la regla [RN-SEG-01](#rn-seg-01-hashing-de-contraseñas)

**Acciones del sistema (salidas)**:

- Si la condición 1. no se cumple el sistema devuelve el error `ERROR_LOGIN_FAILED`
- Si la condición 2. no se cumple el sistema devuelve el error `ERROR_LOGIN_FAILED`

**Trazabilidad**:

- CU-02 Inicio de sesión

### 20.3 Emisión de sesión

**ID**: RN-20.3
**Nombre**: Emisión de sesión.
**Categoría**: Cuentas de usuario.
**Descripción**: Validadas las credenciales según [RN-20.2](#202-coincidencia-de-credenciales), el
sistema abre una familia de sesión y emite dos tokens de vidas distintas: uno de acceso, que no se
persiste, y uno de refresco, que sí.

**Condiciones de validación**:

1. El JWT de acceso caduca a los 15 minutos de emitirse y **no se almacena** en base de datos: se
   verifica por firma.
2. Se crea una fila en `sessions` con `created_at` igual al instante actual y
   `absolute_expires_at` igual a ese instante más 30 días.
3. Se crea su primer token en `refresh_tokens`, con `expires_at` igual al instante actual más 7
   días, **recortado** al `absolute_expires_at` de su sesión.
4. El secreto del token de refresco se genera y se almacena según
   [RN-SEG-02](#rn-seg-02-generación-y-almacenamiento-de-tokens-de-refresco).
5. Cada inicio de sesión abre una familia nueva. Las demás sesiones del usuario no se tocan: puede
   tener el móvil y el portátil abiertos a la vez.

**Acciones del sistema (salidas)**:

- Se devuelven al cliente el JWT de acceso y el secreto del token de refresco, y nada más.
- El recorte de la condición 3 garantiza que ningún token sobreviva a su familia. Sin él, una
  cadena robada que se refrescase a tiempo viviría indefinidamente.
- No se guarda ningún metadato del dispositivo: ni IP ni *user-agent*. Sin pantalla de sesiones
  activas no los usa nadie, y la IP es un dato personal que entraría en RN-70.

**Trazabilidad**:

- CU-02 Inicio de sesión.

### 20.4 Refresco y rotación del token de refresco

**ID**: RN-20.4
**Nombre**: Refresco y rotación del token de refresco.
**Categoría**: Cuentas de usuario.
**Descripción**: El cliente presenta el secreto del token de refresco cuando su token de acceso
caduca. Si el canje es válido, el token se marca como usado y se emite un sucesor en la misma
familia. Un token canjeado dos veces se trata como robo.

**Condiciones de validación**: el canje es válido si se cumplen las cuatro.

1. Existe una fila en `refresh_tokens` cuyo `token_hash` coincide con el hash del secreto
   presentado.
2. Su `used_at` es NULL.
3. Su `expires_at` es posterior al instante actual.
4. Su sesión tiene `revoked_at` NULL y `absolute_expires_at` posterior al instante actual.

**Acciones del sistema (salidas)**:

- Si se cumplen las cuatro: se marca `used_at` con el instante actual, se emite un token sucesor en
  la misma familia con `expires_at` a 7 días recortado al `absolute_expires_at` de la familia, y se
  devuelven ese secreto nuevo y un JWT de acceso nuevo. La sesión se desliza pero nunca pasa del
  tope.
- El marcado de `used_at` se hace condicionado a que siga siendo NULL, en una sola sentencia. Esto
  es lo que hace atómico el canje: de dos peticiones simultáneas del mismo cliente, solo una afecta
  a la fila, y nunca se emiten dos cadenas divergentes.
- Si se cumple la 1 pero falla la 2, el token ya se canjeó antes: o lo tiene el atacante o lo tiene
  el usuario legítimo, y desde el servidor no hay forma de saber cuál. Se revoca la familia entera
  con el motivo `ReuseDetected` según [RN-20.5](#205-revocación-de-sesión) y se devuelve el error
  `ERROR_REFRESH_FAILED`. Ante una sesión comprometida, lo correcto es echar a los dos y obligar a
  reautenticarse.
- Si falla la 1, la 3 o la 4, el sistema devuelve `ERROR_REFRESH_FAILED`. **La respuesta es la
  misma en los tres casos**, sin distinguir el motivo: distinguirlos le diría a un atacante si un
  token existe.
- El refresco no es un caso de uso: no lo inicia ningún actor, lo dispara el cliente al caducar el
  token de acceso.

**Trazabilidad**:

- CU-02 Inicio de sesión (post-condiciones).

### 20.5 Revocación de sesión

**ID**: RN-20.5
**Nombre**: Revocación de sesión.
**Categoría**: Cuentas de usuario.
**Descripción**: Revocar una familia es poner su `revoked_at` y su `revoked_reason`. El alcance de
la revocación depende del motivo, y los tres motivos tienen alcances distintos.

**Condiciones de validación**:

1. `Logout` (0): revoca **únicamente la familia desde la que se pide**. Las demás sesiones del
   usuario siguen abiertas.
2. `ReuseDetected` (1): revoca **la familia en la que se detectó el reuso**, según
   [RN-20.4](#204-refresco-y-rotación-del-token-de-refresco).
3. `PasswordChanged` (2): revoca **todas las sesiones del usuario salvo aquella desde la que se
   está cambiando la contraseña**.
4. Una revocación no pisa a otra: solo se revocan las familias cuyo `revoked_at` sea NULL, de modo
   que un motivo posterior no borra el motivo por el que una familia ya estaba revocada.
5. El servidor identifica «la sesión actual» por el claim `sid` del JWT de acceso, que contiene el
   `session_id` de la familia desde la que se emitió. Los motivos `Logout` (0) y `PasswordChanged`
   (2) resuelven su alcance a partir de ese claim, sin que el cliente tenga que enviar el secreto
   del token de refresco.

**Acciones del sistema (salidas)**:

- Una familia revocada no admite ningún canje: la condición 4 de RN-20.4 falla para todos sus
  tokens, sin necesidad de tocarlos uno a uno.
- Cerrar sesión en el portátil no debe cerrarla en el móvil: de ahí el alcance del motivo 1.
- El motivo 3 conserva la sesión actual porque quien cambia la contraseña ya ha demostrado conocer
  la actual en el paso 7 de CU-04. El objetivo de la regla es echar a quien tuviera la contraseña
  vieja; revocar también la suya contradiría los pasos 9 y 10 del caso de uso, que le llevan a su
  perfil y le muestran el mensaje de éxito.
- **Límite conocido y asumido**: un JWT de acceso ya emitido sigue siendo válido hasta caducar, se
  haya revocado su sesión o no. Es una ventana de hasta 15 minutos y es la contrapartida de no
  consultar la base de datos en cada petición autenticada. Cerrarla exigiría la lista negra de
  tokens que CU-03 anota como posible incremento.
- El `sid` viaja en el cuerpo del JWT, que es Base64Url y por tanto legible por el cliente. Se
  asume: es un identificador entero opaco, no permite deducir el usuario ni el número de sesiones
  ajenas, y no sirve como credencial —cualquier operación que lo use exige además un JWT con firma
  válida—. La alternativa, que el cliente enviase el secreto del token de refresco en el cierre de
  sesión y en el cambio de contraseña, lo sacaría de `lib/api-client.ts` y contradiría EC-40.7.

**Trazabilidad**:

- CU-03 Cierre de sesión.
- CU-04 Cambio de contraseña.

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

- [CU-05](/docs/especificacion-funcional.md#cu-05-borrado-de-cuenta) Borrado de cuenta.
- [CU-07](/docs/especificacion-funcional.md#cu-07-creación-de-un-plano) Creación de un plano.
- [CU-08](/docs/especificacion-funcional.md#cu-08-edición-de-un-plano-propio) Edición de un plano propio.
- [CU-11](/docs/especificacion-funcional.md#cu-11-publicación-de-un-plano) Publicación de un plano.
- [CU-15](/docs/especificacion-funcional.md#cu-15-acceso-y-visualización-de-un-plano) Acceso y visualización de un plano.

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
- [CU-16](/docs/especificacion-funcional.md#cu-16-listado-de-planos-de-un-poi) Listado de planos de un POI.

### 30.3 Purga de borradores

**ID**: RN-30.3
**Nombre**: Purga de borradores.
**Categoría**: Planos de distribución.
**Descripción**: Los planos que se crearon al entrar en el editor y nunca llegaron a guardarse se eliminan físicamente pasado un día.

**Condiciones de validación**:

1. El plano tiene `is_active` = FALSE.
2. Su `creation_date` es anterior a `now() - INTERVAL '1 day'`.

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

## RN-70 Retención y borrado de datos

Reglas sobre qué se elimina, qué se conserva y en qué condiciones, cuando desaparece un usuario o
un dato suyo. La tensión que resuelven es constante en el sistema: el recomendador por
co-ocurrencia y la biblioteca compartida de planos necesitan datos que sobrevivan a quien los
creó, y el usuario tiene derecho a que sus datos personales desaparezcan.

### 70.1 Anonimización como mínimo exigible

**ID**: RN-70.1
**Nombre**: Anonimización como mínimo exigible.
**Categoría**: Retención y borrado de datos.
**Descripción**: Cuando haya que eliminar un dato de un usuario y ese dato no pueda eliminarse sin destruir información que el sistema necesita conservar, se destruye el vínculo con la persona en lugar del dato. La anonimización es el mínimo exigible, no una alternativa cómoda al borrado.

**Condiciones de validación**:

1. El dato está asociado a un usuario cuya información hay que eliminar.
2. Eliminar el dato destruiría información que el sistema necesita conservar para una funcionalidad ya especificada.

**Acciones del sistema (salidas)**:

- Si se cumplen 1 y 2, el sistema pone a NULL toda referencia al usuario en ese dato y vacía los campos de texto libre del mismo que puedan contener datos personales.
- Si no se cumple 2, el dato se elimina físicamente.
- El sistema no conserva ninguna clave, token ni tabla auxiliar que permita reconstruir el vínculo. Sustituir el identificador del usuario por un seudónimo estable **no** cumple esta regla: un identificador seudonimizado sigue siendo un dato personal.

**Trazabilidad**:

- CU-05 Borrado de cuenta.

### 70.2 Borrado de cuenta

**ID**: RN-70.2
**Nombre**: Borrado de cuenta.
**Categoría**: Retención y borrado de datos.
**Descripción**: El borrado de una cuenta elimina los datos personales y de perfil del usuario y anonimiza, según [RN-70.1](#701-anonimización-como-mínimo-exigible), aquellos de sus datos que el sistema necesita conservar.

**Condiciones de validación**:

1. Se eliminan físicamente, por ser datos personales sin uso estadístico: la entrada de `users`,
   sus sesiones y los tokens de refresco de estas (`sessions` y `refresh_tokens`), sus
   suscripciones a puntos de venta, las referencias de los planos que tuviera guardados en [Tu
   Biblioteca] (`user_layouts`) y sus upvotes (`upvotes`).
2. Se anonimizan poniendo a NULL la referencia al autor: las listas de la compra de las que era autor y los planos de los que era propietario.
3. A las listas de la compra del usuario se les aplica antes el umbral de [RN-70.3](#703-desactivación-de-una-lista-de-la-compra): las que no aportan nada al recomendador se eliminan en lugar de anonimizarse.
4. Los upvotes se eliminan **antes** que la entrada de `users`, y en la misma transacción se
   decrementa el `num_upvotes` de cada vinculación afectada. El `ON DELETE CASCADE` de
   `upvotes.user_id` queda como red de seguridad que no debe llegar a dispararse: si lo hiciera,
   los contadores quedarían por encima del número real de votos, porque un borrado en cascada no
   pasa por la aplicación.
5. El número de usuarios que tienen cada plano en su biblioteca se cuenta **antes** de eliminar las
   filas de `user_layouts` del usuario que se va. Después ya no se distingue «nadie más lo tenía»
   de «solo lo tenía él».

**Acciones del sistema (salidas)**:

- El upvote se elimina y no se anonimiza porque es una opinión atribuida a una persona: sin autor no se puede garantizar que un par plano-POI no acumule votos de la misma cuenta. La valoración de los pares afectados baja en consecuencia, y es el comportamiento correcto.
- El plano se anonimiza y no se elimina porque otros usuarios pueden tenerlo importado en su biblioteca. Anonimizar un plano es poner a NULL su `owner_id` y vaciar su `description`, que es texto libre y puede contener datos personales. Un plano con `owner_id` NULL no lo puede modificar, vincular ni publicar nadie ([RN-30.1](#301-propiedad-y-edición-de-un-plano)).
- Dos clases de plano se eliminan físicamente en vez de anonimizarse, por aplicación de [RN-70.1](#701-anonimización-como-mínimo-exigible): los borradores (`is_active` = FALSE), que nunca llegaron a guardarse, y los planos no publicados que ningún otro usuario tiene en su biblioteca. Un plano así, con `owner_id` a NULL, no aparecería en ninguna consulta del sistema —no está en el listado de ningún POI porque no está publicado, y no está en ninguna biblioteca—: anonimizarlo solo dejaría una fila invisible e inmodificable para siempre. Es el mismo criterio que aplica [RN-70.5](#705-borrado-de-un-plano-de-la-biblioteca) cuando el propietario quita el plano de su biblioteca estando vivo.
- La operación es atómica: un borrado parcial dejaría datos personales huérfanos. Si falla cualquier paso no se aplica ninguno y el error se devuelve según [EC-50.1](/docs/CODING_STANDARDS.md).
- Al eliminarse sus sesiones quedan cerradas todas las del usuario, en todos sus dispositivos. Un
  JWT de acceso ya emitido sigue siendo válido hasta caducar, límite conocido y asumido del diseño
  de sesión ([RN-20.5](#205-revocación-de-sesión)).

**Trazabilidad**:

- CU-05 Borrado de cuenta.
- CU-17 Upvote y retirada de upvote, que la cita en su post-condición sobre el efecto del borrado de cuenta en los recuentos.

### 70.3 Desactivación de una lista de la compra

**ID**: RN-70.3
**Nombre**: Desactivación de una lista de la compra.
**Categoría**: Retención y borrado de datos.
**Descripción**: Cuando el usuario borra una lista de la compra desde la interfaz, la lista se conserva desactivada si aporta datos al recomendador por co-ocurrencia y se elimina físicamente si no aporta nada.

**Condiciones de validación**:

1. La lista tiene dos o más items con `is_bought` = TRUE.

**Acciones del sistema (salidas)**:

- Si se cumple 1, el sistema actualiza `is_active` a FALSE y `deactivation_date` a la fecha actual. La lista deja de ser accesible para el usuario y sigue contando para el recomendador.
- Si no se cumple 1, el sistema elimina la lista y sus items físicamente. Con menos de dos productos comprados no se forma ninguna pareja —una lista de *n* productos aporta *n*(*n*−1)/2 parejas, y con *n* < 2 son cero—, así que conservarla solo ocuparía espacio.
- El umbral cuenta productos **comprados**, no productos listados: la co-ocurrencia que interesa es la de lo que se compró junto, no la de lo que se apuntó junto.
- Los items no comprados de una lista desactivada **no se purgan**. La lista se conserva tal como el usuario la dejó, lo que mantiene abierta la posibilidad de ofrecer más adelante su recuperación dentro de un plazo, apoyada en `creation_date` y `deactivation_date`.
- En ambos casos la acción es irreversible desde la interfaz mientras no exista esa recuperación: el usuario no puede recuperar una lista borrada.

**Trazabilidad**:

- CU de borrado de una lista de la compra, pendiente de especificar.
- CU-05 Borrado de cuenta, que aplica el mismo umbral a través de [RN-70.2](#702-borrado-de-cuenta).

### 70.4 Purga de sesiones caducadas

**ID**: RN-70.4
**Nombre**: Purga de sesiones caducadas.
**Categoría**: Retención y borrado de datos.
**Descripción**: Las sesiones caducadas y las revocadas no se conservan indefinidamente. Un proceso
periódico las elimina físicamente.

**Condiciones de validación**:

1. Se elimina toda fila de `sessions` cuyo `absolute_expires_at` sea anterior al instante actual.
2. Se elimina toda fila de `sessions` cuyo `revoked_at` sea anterior a hace 7 días.
3. Los tokens de las familias eliminadas desaparecen con ellas por el `ON DELETE CASCADE` de
   `refresh_tokens.session_id`; no hace falta borrarlos aparte.

**Acciones del sistema (salidas)**:

- La purga se ejecuta a diario desde el mismo proceso en segundo plano que el escaneo de precios.
  No introduce infraestructura nueva.
- Las familias revocadas se retienen 7 días para poder diagnosticar un incidente de reuso después
  de que ocurra. Pasado ese plazo no aportan nada.
- Aquí no se anonimiza: [RN-70.1](#701-anonimización-como-mínimo-exigible) no aplica porque una
  sesión no tiene valor estadístico para el recomendador, es un dato personal puro.

**Trazabilidad**:

- No la invoca ningún caso de uso: es un proceso periódico del sistema. La complementa
  [RN-70.2](#702-borrado-de-cuenta), que borra las sesiones de una cuenta al eliminarla.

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

## RN-SEG

### RN-SEG-01 Hashing de contraseñas

**ID**: RN-SEG-01
**Nombre**: Protección, Hashing y Almacenamiento Seguro de Contraseñas de Usuario
**Categoría**: Seguridad Criptográfica y Protección de Datos

#### Descripción general

El sistema jamás almacenará, procesará o transmitirá contraseñas en texto plano ni utilizará algoritmos de cifrado reversibles. Toda contraseña proporcionada por un usuario durante la creación de cuenta o actualización de credenciales debe ser transformada de manera irreversible mediante el uso del algoritmo `Argon2id`.

**Alcance**: esta regla se aplica exclusivamente a las **contraseñas de usuario**, que son secretos
de baja entropía elegidos por una persona. Los secretos de alta entropía generados por el propio
sistema —los tokens de refresco, y en el futuro los de recuperación de contraseña— se rigen por
[RN-SEG-02](#rn-seg-02-generación-y-almacenamiento-de-tokens-de-refresco), que exige un hash rápido
y determinista. Lo que decide el algoritmo es la entropía del secreto que se protege, no la
importancia del dato.

#### Requisitos de Criptografía

1. Algoritmo de Hashing:
   1. La generación del hash se realizará mediante Argon2id.
   2. Parámetros mínimos obligatorios:
      1. Memoria: 19MB
      2. Iteraciones: 2
      3. Paralelismo: 1 thread
2. Uso de Salt:
   1. Cada contraseña se combina con un Salt aleatorio generado por un Generador de Números Pseudoaleatorios Criptográficamente Seguros (`RandomNumberGenerator` en nuestro caso .NET).
   2. La longitud mínima del Salt será de 16 bytes.
   3. Queda prohibido el uso de Salts estáticos, globales o reutilizados entre usuarios.
3. Prohibiciones:
   1. No usar funciones hash obsoletas o rápidas para contraseñas de usuario: queda prohibido el
      uso de `MD5`, `SHA-1` o `SHA-256` simple. La prohibición existe porque una contraseña humana
      está en un diccionario y encarecer cada intento es lo único que frena la fuerza bruta
      *offline*; sobre un secreto de 256 bits generado por el sistema no hay diccionario que
      recorrer, y ahí rige RN-SEG-02.
   2. No usar cifrado reversible: queda prohibido el uso de algorimos simétricos o asimétricos para guardado de contraseñas.
   3. Cero registros en logs: las contraseñas en texto plano no deben de ser registradas en ningún tipo de logs del sistema, trazas de error, memoria caché o parámetros de URL.

#### Especificación de Persisitencia en Base de Datos

Se almacenará el resultado usando el Formato Estándar Criptográfico PHC en la columna `password_hash` de la tabla `users`:

```text
Formato:
$<algoritmo>$v=<versión>$m=<memoria>,t=<iteraciones>,p=<paralelismo>$<salt_base64>$<hash_base64>

Ejemplo:
$argon2id$v=19$m=19456,t=2,p=1$Q2FiZWNhU2FsdDEyMw$7g3kR/S2v...
```

#### Verificación durante el Inicio de Sesión

1. Al autenticar a un usuario, el sistema no intentará "desdescifrar" la contraseña recuperada de la base de datos.
2. Extraerá el Salt y parámetros de la cadena guardada en la base de datos.
3. Aplicará exactamente el mismo algoritmo a la contraseña recién ingresada por el usuario en el Login.
4. La comparación de los dos hashes debe realizarse utilizando un algoritmo de tiempo constante (ej. `CryptographicOperations.FixedTimeEquals` en .NET) para prevenir ataques de temporización.

#### Trazabilidad

- Casos de Uso que la invocan:
  - CU-01 Registro de usuario.
  - CU-02 Inicio de sesión.
  - CU-04 Cambio de contraseña.
- Reglas de Negocio que la invocan:
  - RN-20.2 Coincidencia de credenciales
- Estándares de referencia: OWASP Password Storage Cheat Sheet, [argon2-cffi parameters](https://argon2-cffi.readthedocs.io/en/stable/parameters.html)

### RN-SEG-02 Generación y almacenamiento de tokens de refresco

**ID**: RN-SEG-02
**Nombre**: Generación y Almacenamiento de Tokens de Refresco
**Categoría**: Seguridad Criptográfica y Protección de Datos

#### Descripción general

El secreto de un token de refresco es un valor de alta entropía generado por el sistema, nunca
elegido por una persona. Se entrega al cliente una sola vez y en base de datos se almacena
únicamente su hash. A diferencia de las contraseñas
([RN-SEG-01](#rn-seg-01-hashing-de-contraseñas)), el hash debe ser **rápido y determinista**.

#### Requisitos de Criptografía

1. Generación:
   1. El secreto son 32 bytes obtenidos de un Generador de Números Pseudoaleatorios
      Criptográficamente Seguro (`RandomNumberGenerator` en .NET).
   2. Se codifica en Base64Url, lo que da 43 caracteres, y así viaja al cliente.
   3. Cada emisión genera un secreto nuevo: no se reutiliza entre sesiones ni entre canjes de una
      misma sesión.
2. Almacenamiento:
   1. Se guarda el SHA-256 del secreto en hexadecimal minúsculo, 64 caracteres exactos, en la
      columna `token_hash` de `refresh_tokens`.
   2. **Sin salt y sin pepper.** El hash tiene que ser determinista porque la columna es la clave
      de búsqueda del refresco, con índice UNIQUE.
   3. El secreto en claro no se almacena en ninguna parte.
3. Prohibiciones:
   1. Cero registros: el secreto en claro no debe aparecer en logs, trazas de error, memoria caché
      ni parámetros de URL.
   2. Queda prohibido devolver al cliente el `token_id`. El `session_id` viaja **únicamente** como
      claim `sid` del JWT de acceso, según la condición 5 de
      [RN-20.5](#205-revocación-de-sesión); no aparece en ningún cuerpo de respuesta ni en ninguna
      URL. Lo único que sale del servidor por el canal del refresco sigue siendo el secreto opaco.

#### Por qué no se usa Argon2id

1. Argon2id genera un salt por fila, de modo que el hash **no es determinista**. Como el token
   llega del cliente sin identificación, encontrar su fila obligaría a recorrer la tabla entera
   verificando fila a fila, a 19 MB y ~50 ms por verificación: un vector de denegación de servicio.
2. El coste de Argon2id existe para proteger secretos de baja entropía. Sobre 32 bytes de un CSPRNG
   no hay diccionario ni tabla arcoíris posible: el hash lento encarecería la operación legítima y
   dejaría igual de imposible la del atacante.
3. Por el mismo motivo **no se requiere comparación en tiempo constante** aquí. La comparación la
   hace el índice de PostgreSQL, y una fuga temporal sobre el hash no revela el token, porque
   invertir SHA-256 sigue siendo inviable. En contraseñas el tiempo constante sí importa porque el
   candidato es adivinable.

#### Trazabilidad

- Casos de Uso que la invocan:
  - CU-02 Inicio de sesión.
- Reglas de Negocio que la invocan:
  - RN-20.3 Emisión de sesión.
  - RN-20.4 Refresco y rotación del token de refresco.
- Estándares de referencia: OWASP Cheat Sheet on JSON Web Tokens, sección de tokens de refresco.

## Plantilla

**ID**: RN-
**Nombre**:
**Categoría**:
**Descripción**:

**Condiciones de validación (Lógica --)**:

**Acciones del sistema (salidas)**:

**Trazabilidad**: