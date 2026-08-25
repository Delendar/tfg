# Escenarios de uso

## Plantilla

**ID**: CU-
**Nombre**:
**Actor principal**:
**Descripción**:

**Pre-condiciones**:

1.

**Flujo principal**:

1.

**Flujos alternativos**:

**Post-condiciones**:

## Glosario

[Tu Biblioteca]: espacio personal del usuario que hace referencia a la información sobre sus datos guardados persistentes en el sistema que no hacen referencia a datos de usuario como contraseña, nombre, correo... sino que hacen referencia a planos, listas de la compra...

## Datos de usuario

### CU-01 Registro de usuario

**ID**: CU-01
**Nombre**: Registro de usuario
**Actor** principal: Cliente (Usuario no autenticado)
**Descripción**: El cliente no autenticado se registra para tener una cuenta propia en el sistema y poder acceder a las funcionalidades.

**Pre-condiciones**:

1. El usuario no tiene la sesión iniciada. No existe un token JWT activo proporcionado por el sistema que le identifique en el mismo.
2. El identificador único que el usuario aporte (correo electrónico) debe de no estar registrado previamente en la base de datos del sistema.

**Flujo principal**:

1. El cliente navega a la pantalla de "Registrarse".
2. El cliente visualiza los campos de texto obligatorios etiquetados como "Nombre de usuario (\*)", "Correo electrónico (\*)" y "Contraseña (\*)". El \* indica que son obligatorios.
3. El cliente introduce en los campos de texto su nombre de usuario, correo electrónico y contraseña. (Invoca reglas de negocio [RN-10](/docs/logica-de-negocio.md#rn-10-validaciones-de-datos-de-usuario) y [RN-SEG-01](/docs/logica-de-negocio.md#rn-seg-01-hashing-de-contraseñas))
4. El cliente acciona el botón de "Crear cuenta".
5. El sistema valida los campos de nombre de usuario y correo electrónico.
6. El sistema guarda el nuevo registro de usuario.
7. El sistema muestra un mensaje de "Bienvenido, `nombre de usuario`!".
8. El sistema navega a la homepage de la página web.

**Flujos alternativos**:

- 4a. El cliente no rellena alguno de los campos obligatorios. El sistema proporciona un mensaje de "Por favor, rellene los campos obligatorios para registrarse."
- 5a. El campo de nombre de usuario no se valida con éxito. El nombre de usuario ya existe, el sistema muestra con un mensaje de error "Ya existe una cuenta registrada con ese nombre de usuario."
- 5b. El campo de correo electrónico no se valida con éxito. El correo electrónico ya existe, el sistema muestra con un mensaje de error "Ya existe una cuenta registrada con ese correo electrónico."
- 5c. El campo de correo electrónico no se valida con éxito. El correo electrónico no tiene la sintaxis propia de un correo electrónico real, el sistema muestra un mensaje de error "Por favor introduzca un correo electrónico válido."

**Post-condiciones**:

1. El nuevo usuario queda registrado en la base de datos como usuario sin correo electrónico verificado.
2. La contraseña del nuevo usuario queda guardada encriptada en la base de datos.
3. El usuario pasa a tener una sesión inciada mediante un token JWT para comunicarse con el sistema.

### CU-02 Inicio de sesión

**ID**: CU-02
**Nombre**: Iniciar sesión
**Actor principal**: Cliente (usuario no autenticado)
**Descripción**: el cliente, usuario no autenticado, inicia sesión en su cuenta para acceder a las funcionalidades del sistema.

**Pre-condiciones**:

1. El usuario no está autenticado.

**Flujo principal**:

1. El usuario navega a la pantalla de inicio de sesión.
2. El usuario visualiza los campos de texto de "Correo electrónico" y "Contraseña".
3. El usuario rellena ambos campos obligatorios.
4. El usuario acciona el botón "Iniciar sesión".
5. El sistema, en cliente, valida el campo de "Correo electrónico". (reglas de negocio [RN-10.3](/docs/logica-de-negocio.md#rn-10-validaciones-de-datos-de-usuario))
6. El sistema realiza una petición de login.
7. El sistema valida la coincidencia de credenciales de correo electrónico y contraseña invocando la regla [RN-20.2](/docs/logica-de-negocio.md#202-coincidencia-de-credenciales)
8. El sistema responde y guarda la autenticación del usuario.
9. El sistema navega al usuario a la página principal.

**Flujos alternativos**:

5a. La validación de sintaxis del correo electrónico falla.
6a. El sistema muestra un error "El correo no es válido. Por favor introduzca un correo electrónico válido."

7b. La validación de coincidencia de credenciales falla.
8b. El sistema muestra el error "Las credenciales no son correctas. No existe usuario registrado con ese correo electrónico o la contraseña es incorrecta"

**Post-condiciones**:

1. El usuario está autenticado.
2. Existe una familia de sesión nueva en `sessions`, con su primer token de refresco asociado,
   según [RN-20.3](/docs/logica-de-negocio.md#203-emisión-de-sesión). Las sesiones que el usuario
   tuviera abiertas en otros dispositivos no se ven afectadas.
3. El cliente ha recibido un JWT de acceso con 15 minutos de vida y el secreto del token de
   refresco, generado según
   [RN-SEG-02](/docs/logica-de-negocio.md#rn-seg-02-generación-y-almacenamiento-de-tokens-de-refresco).
4. Mientras la sesión siga viva, el cliente renueva su token de acceso presentando el de refresco,
   que rota en cada uso, según
   [RN-20.4](/docs/logica-de-negocio.md#204-refresco-y-rotación-del-token-de-refresco). El refresco
   no es un caso de uso aparte: no lo inicia el usuario, lo dispara el cliente al caducar el token
   de acceso.

### CU-03 Cierre de sesión

**ID**: CU-03
**Nombre**: Cierre de sesión
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: La desactivación de la renovación del JWT del usuario con objetivo de alcanzar su caducidad.

**Pre-condiciones**:

1. El usuario está autenticado, cuenta con un token JWT activo, en uso y su respectivo token de refresco está activo.

**Flujo principal**:

1. El usuario visualiza el botón de "Cerrar sesión".
2. El usuario pulsa el botón de "Cerrar sesión".
3. El sistema revoca en servidor la familia de sesión desde la que se pide, con el motivo `Logout`
   ([RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión)), y el cliente descarta su token
   de acceso.
4. El sistema navega el cliente a la pantalla de inicio de sesión.

**Post-condiciones**:

1. La familia de sesión queda revocada: su token de refresco deja de poder canjearse y el cliente
   no puede renovar el acceso.
2. Las demás sesiones del usuario siguen abiertas. Cerrar sesión en el portátil no la cierra en el
   móvil.
3. El JWT de acceso ya emitido sigue siendo válido hasta caducar, como máximo 15 minutos. Es un
   límite conocido y asumido, no un fallo; ver
   [RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión).

Posibles incrementos: Elaborar un sistema de blacklist de tokens con Redis en el backend para inhabilitar tokens con los que se haya cerrado sesión hasta la expiración del token.

### CU-04 Cambio de contraseña

**ID**: CU-04
**Nombre**: Cambio de contraseña.
**Actor principal**: Cliente (Usuario autenticado)
**Descripción**: El usuario cambia su contraseña actual por una nueva.

**Pre-condiciones**:

1. El usuario está autenticado.
2. El cliente se encuentra ejecutando el [CU-06 Visualizar datos del usuario]

**Flujo principal**:

1. El usuario visualiza el botón de "Cambiar contraseña".
2. El usuario acciona el botón de "Cambiar contraseña".
3. El sistema muestra un formulario con dos campos de texto "Contraseña actual" y "Contraseña nueva".
4. El usuario rellena ambos campos de texto.
5. El usuario acciona el botón de "Guardar nueva contraseña".
6. El sistema envía una petición de cambio de contraseña.
7. El sistema valida las contraseñas.
8. El sistema ejecuta el cambio de contraseña y revoca todas las demás sesiones del usuario
   ([RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión)).
9. El sistema navega al usuario hasta la página de ver los datos de su perfil.
10. El sistema muestra un mensaje de "Contraseña modificada correctamente".

**Flujos alternativos**:

8a. El sistema no valida con éxito el cambio de contraseña. La "Contraseña actual" proveeida no es igual a la guardada en el sistema.
9a. El sistema devuelve al usuario el fallo en la validación.
10a. El sistema muestra al usuario el error en el cambio de la contraseña con el mensaje "La contraseña actual no es correcta".

**Post-condiciones**:

1. El sistema actualiza la contraseña del usuario en el almacenamiento persistente con la nueva contraseña.
2. Todas las sesiones del usuario quedan revocadas con el motivo `PasswordChanged`, **salvo aquella
   desde la que se hace el cambio**, que sigue abierta para que el usuario pueda continuar hasta su
   perfil (pasos 9 y 10). Se aplica
   [RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión).

### CU-05 Borrado de cuenta

**ID**: CU-05
**Nombre**: Borrado de cuenta
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario autenticado elimina su cuenta de la base de datos mediante una acción irreversible.

**Pre-condiciones**:

1. El usuario está autenticado con una sesión activa.

**Flujo principal**:

1. El usuario navega a hasta la página de ver los datos de su perfil.
2. El usuario acciona el botón de "Eliminar mi cuenta".
3. El sistema muestra alusuario un mensaje con la información y elecciones: "Está seguro que desea empezar el proceso de borrado de la cuenta? Esto es una acción irreversible y se perderán todos los datos de su perfil y cuenta. En caso de querer usar otra vez la aplicación deberá crearse una cuenta nueva." así como dos opciones "Si, seguir con el proceso." y "NO.". La segunda opción "NO" será el botón predeterminado para la navegación por teclado.
4. El cliente acciona el botón "Si, seguir con el proceso.".
5. El sistema muestra al usuario un mensaje con la información y elecciones: "Por favor, confirme nuevamente que desea borrar su cuenta. Esta es una acción irreversible y se perderán todos los datos de su perfil y cuenta. Tus listas y planos creados se anonimizarán para su uso interno estadístico." así como dos opciones: "Sí, deseo borrar mi cuenta." y "NO, no borres mi cuenta."
6. El cliente acciona el botón "Sí, deseo borrar mi cuenta.".
7. El sistema realiza una petición para el borrado de la cuenta del usuario.
8. El sistema cierra la sesión del usuario.
9. El sistema muestra un mensaje al usuario "Cuenta borrada con éxito."

**Flujos alternativos**:

4a. El cliente acciona el botón "NO".
5a. El sistema aborta el proceso de borrado de cuenta sin modificaciones.
6a. El sistema navega al usuario a la página de ver los datos de su perfil.

6b. El cliente acciona el botón "NO, no borres mi cuenta.".
7b. El sistema aborta el proceso de borrado sin modificaciones.
8b. El sistema muestra al usuario un modal con un mensaje "Proceso de borrado de cuenta abortado."
9b. El sistema navega al usuario a la página de ver los datos de su perfil.

**Post-condiciones**:

- Los datos personales y de perfil del usuario quedan eliminados del almacenamiento persistente: su entrada en `users`, sus sesiones y sus tokens de refresco (`sessions` y `refresh_tokens`), sus suscripciones a puntos de venta, las referencias de los planos que tuviera guardados en [Tu Biblioteca] y sus upvotes. Se aplica [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta).
- Las listas de la compra del usuario quedan anonimizadas, no eliminadas: pierden la referencia a su autor y se conservan de forma no atribuible como material estadístico del recomendador por co-ocurrencia. Las que no aportan nada al recomendador se eliminan físicamente, según [RN-70.3](/docs/logica-de-negocio.md#703-desactivación-de-una-lista-de-la-compra).
- Los planos creados por el usuario quedan anonimizados, no eliminados: pierden la referencia a su propietario y su descripción, y siguen disponibles para los usuarios que los tuvieran importados en su biblioteca. Nadie puede volver a modificarlos, vincularlos ni publicarlos. Se aplica [RN-30.1](/docs/logica-de-negocio.md#301-propiedad-y-edición-de-un-plano).
- Se exceptúan de la anonimización, y se eliminan físicamente, los borradores del usuario y sus planos no publicados que ningún otro usuario tenga en su biblioteca: sin propietario no aparecerían en ninguna consulta del sistema, así que anonimizarlos solo dejaría filas invisibles. Se aplica [RN-70.1](/docs/logica-de-negocio.md#701-anonimización-como-mínimo-exigible).
- Los votos del usuario se eliminan y el número de votos de las vinculaciones afectadas baja en consecuencia. Se aplica [RN-40.2](/docs/logica-de-negocio.md#402-upvote-único-por-usuario-y-par).
- El sistema no conserva ningún dato que permita volver a relacionar al usuario borrado con las listas y los planos anonimizados.
- De forma general, y para los datos que se añadan al sistema en el futuro, cuando el borrado de un dato del usuario no sea posible sin destruir información que el sistema necesita conservar se aplica la anonimización como requisito mínimo. Se aplica [RN-70.1](/docs/logica-de-negocio.md#701-anonimización-como-mínimo-exigible).

### CU-06 Visualizar datos del usuario

**ID**: CU-06
**Nombre**: Visualizar datos del usuario
**Actor principal**: Cliente (usuario autenticado)
**Descripción**: El usuario navega a una pantalla del sistema para ver sus datos de perfil asignados a su cuenta de usuario.

**Pre-condiciones**:

1. El usuario está autenticado.

**Flujo principal**:

1. El usuario selecciona la opción "Mi Perfil" en el menú de navegación.
2. El sistema recupera los datos del usuario.
3. El sistema muestra la pantalla de Perfil con los datos del usuario:
   1. Nombre de usuario
   2. Correo electrónico

**Flujos alternativos**:

2a. Si la sesión del usuario ha caducado mientras intentaba entrar, el sistema lo redirige al Login con el mensaje "Sesión expirada".

**Post-condiciones**:

1. La información sobre el usuario se presenta al usuario.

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
4a. El sistema le ofrece un formulario con los campos de la dirección por separado —nombre del punto de venta, calle, número, piso, localidad, provincia y código postal— y, opcionalmente, unas coordenadas aproximadas.
5a. El usuario rellena al menos el nombre del punto de venta y la dirección, y el flujo continúa en el paso 5.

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

## No implementar

[DEPRECATED] Cambio de correo electrónico

Pre-condiciones:

1. El usuario tiene una sesión activa. El usuario posee un token JWT válido y vivo con el que autenticarse.

Flujo:

1. El usuario accede a sus datos del perfil.
2. El usuario accede al formulario para modificar sus correo electrónico.
3. El usuario proporciona el nuevo correo electrónico deseado y su contraseña actual para validar el cambio.
4. El correo electrónico se valida correctamente como correo válido.
5. Los datos de correo electrónico y contraseña se envían al sistema. La contraseña es correcta.
6. Se actualiza el correo electrónico del registro de la base de datos con el nuevo correo proporcionado por el usuario.

Alternativa 1. Error. El nuevo correo electrónico no se valida correctamente:

1. ...
2. ...
3. ...
4. El nuevo correo electrónico se intenta validar y falla.
5. Se informa al usuario de que el correo electrónico no es válido.

Alternativa 2. Error. El nuevo correo electrónico ya está en uso:

1. ...
2. ...
3. ...
4. ...
5. El nuevo correo electrónico se contrasta con la base de datos y se encuentra un registro existente.
6. Se informa al usuario que el correo electrónico ya está en uso y por ende no es válido.

Alternativa 3. Error. La contraseña proporcionada no coincide:

1. ...
2. ...
3. ...
4. ...
5. La contraseña para verificar la identidad del usuario no coincide con la actual en el registro del sistema. La validación falla.
6. Se informa al usuario de que la contraseña no es correcta.

Post-condiciones:

1. El sistema actualiza el registro del usuario en la base de datos del sistema para identificar al usuario con el nuevo correo proporcionado.
