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

- Los datos personales y de perfil del usuario quedan eliminados del almacenamiento persistente: su entrada en `users`, sus sesiones y sus tokens de refresco (`sessions` y `refresh_tokens`), sus suscripciones a puntos de venta, las referencias de los planos que tuviera guardados en [Tu Biblioteca] y sus upvotes. Se aplica [RN-70.2](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).
- Las listas de la compra del usuario quedan anonimizadas, no eliminadas: pierden la referencia a su autor y se conservan de forma no atribuible como material estadístico del recomendador por co-ocurrencia. Las que no aportan nada al recomendador se eliminan físicamente, según [RN-70.3](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).
- Los planos creados por el usuario quedan anonimizados, no eliminados: pierden la referencia a su propietario y siguen disponibles para los usuarios que los tuvieran importados en su biblioteca. Nadie puede volver a modificarlos.
- El sistema no conserva ningún dato que permita volver a relacionar al usuario borrado con las listas y los planos anonimizados.
- De forma general, y para los datos que se añadan al sistema en el futuro, cuando el borrado de un dato del usuario no sea posible sin destruir información que el sistema necesita conservar se aplica la anonimización como requisito mínimo. Se aplica [RN-70.1](/docs/logica-de-negocio.md#rn-70-retención-y-borrado-de-datos).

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

### Creación de un plano

Filosofía `ID First` de forma que se asegure al usuario un autoguardado en caso de salirse de la interfaz antes de lo esperado.

Pre-condiciones:

1. El usuario tiene una sesión activa. El usuario posee un token JWT válido y vivo con el que autenticarse.

Flujo:

1. El usuario accede a la interfaz de edición de planos mediante una acción de crear un nuevo plano (e.j. boton).
2. Se envía al servidor la petición de crear una nueva entrada para el plano en la base de datos. Datos del plano vacíos, fecha de creación al momento y parámetro `IsActive` a FALSE. Se devuelve al frontend el ID del plano para permitir el autoguardado en edición.

Alternativa 1:
3. El usuario decide guardar manualmente el plano (e.j. botón GUARDAR) por lo que se envía al sistema una actualización para esa nueva entrada activar el plano `IsActive` > TRUE.

Post-condiciones:

1. El plano debe de estar registrado y guardado en las bases de datos del sistema.
2. La relación entre el plano y el usuario debe de estar guardada en la tabla que lo refleje.

### Edición de un plano propio

Pre-condiciones: se ha iniciado sesión + se ha accedido a un plano guardado A

Flujo directo:
Se accederá a la interfaz de edición de un plano en la cual el plano base de la interfaz será el plano A accedido por el usuario.

Post-condiciones:

1. el plano en al que se realizaron modificaciones se guardará actualizado en la biblioteca del usuario.
2. si el plano estaba registrado en las bases de datos en la nube como un plano guardado y accesible a otros usuarios, entonces al modificarlo y guardarlo también se actualizará en los registro de la nube con las nuevas modificaciones

### Edición de un plano de terceros (fork de un plano en la nube)

### Guardado de un plano a [Tu Biblioteca]

### Subida de un plano al repositorio público en la nube

### Acceso a [Tu Biblioteca]

Pre-condiciones:

1. se ha iniciado sesión

Flujo directo:
Mediante una acción (i.e. click) se accederá a una pantalla en la cual se expongan los planos guardados por el usuario, tanto propios como de terceros. En esa lista se podrá acceder a: visualización, modificación, guardado en nube (registro de un plano en las bases de datos de la nube para acceso a otros), o eliminación.

Post-condiciones:

1. se presenta al usuario una pantalla en la cual sea capaz de ver la lista de planos con las acciones posibles descritas

### Acceso/visualizacion de un plano

Pre-condiciones:

1. se ha iniciado sesión

Flujo directo:
Con la lista de planos guardados accesibles por el usuario se permitirá acceder mediante una acción (como un click) a la visualización del plano.

Post-condiciones:

1. se presenta al usuario una pantalla en la cual sea capaz de visualizar el plano

### Creación de un plano (Acceso a [Tu Biblioteca] + Acceso a interfaz de )

Pre-condiciones: se ha iniciado sesión + se ha accedido a [Tu Biblioteca]

Flujo directo:
Se accederá a la interfaz de edición de un plano en la cual el plano base será un plano vacío.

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
