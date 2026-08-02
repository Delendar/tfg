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

### Creación de usuario

**ID**: CU-01
**Nombre**: Registrar un nuevo usuario
**Actor** principal: Cliente (Usuario no autenticado)
**Descripción**: El cliente no autenticado se registra para tener una cuenta propia en el sistema y poder acceder a las funcionalidades.

**Pre-condiciones**:

1. El usuario no tiene la sesión iniciada. No existe un token JWT activo proporcionado por el sistema que le identifique en el mismo.
2. El identificador único que el usuario aporte (correo electrónico) debe de no estar registrado previamente en la base de datos del sistema.

**Flujo principal**:

1. El cliente navega a la pantalla de "Registrarse".
2. El cliente visualiza los campos de texto obligatorios etiquetados como "Nombre de usuario (\*)", "Correo electrónico (\*)" y "Contraseña (\*)". El \* indica que son obligatorios.
3. El cliente introduce en los campos de texto su nombre de usuario, correo electrónico y contraseña. (Invoca reglas de negocio [RN-10](/Documentacion/logica-de-negocio.md#rn-10-validaciones-de-datos-de-usuario))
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

### Inicio de sesión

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
5. El sistema valida el campo de "Correo electrónico". (reglas de negocio [RN-10.3](/Documentacion/logica-de-negocio.md#rn-10-validaciones-de-datos-de-usuario))
6. El sistema contrasta el usua

**Flujos alternativos**:

**Post-condiciones**:

Pre-condiciones:

1. El usuario no tiene la sesión iniciada. No existe un token JWT activo proporcionado por el sistema que le identifique en el mismo.
2. El usuario ha de proporcionar mediante un formulario unos datos necesarios para iniciar sesión: correo electrónico y contraseña.
3. Los datos proporcionados por el usuario para iniciar sesión (correo electrónico y contraseña) deben de haber sido registrados previamente para un usuario en la base de datos del sistema.

Flujo:

1. El usuario accede a la pantalla del formulario para iniciar sesión.
2. Introduce los datos de correo electrónico y contraseña.
3. Se valida sintácticamente el correo electrónico. El correo electrónico es válido.
4. Se envian correo electrónico y contraseña al sistema. Se encuentra ese usuario registrado con el mismo correo electrónico y contraseña.
5. El sistema provee con un token JWT para identificar al usuario y mantener la sesión iniciada.

Alternativa 1. Error. Correo no válido:

1. ...
2. ...
3. Se valida sintácticamente el correo electrónico. El correo electrónico no es válido.
4. Se informa al usuario de que el texto que contiene el correo electrónico no está bien formado.

Alternativa 2. Error. No se han encontrado registros en el sistema con ese correo electrónico:

1. ...
2. ...
3. ...
4. Se envian correo electrónico y contraseña al sistema. No se encuentra un registro con ese correo electrónico.
5. Se informa al usuario de que alguno o ambos de los campos aportados no son correctos.

Alternativa 3. Error. La contraseña no es correcta:

1. ...
2. ...
3. ...
4. Se envian correo electrónico y contraseña al sistema. Se encuentra un registro con el correo pero la contraseña no es igual.
5. Se informa al usuario de que alguno o ambos de los campos aportados no son correctos.

Post-condiciones:

1. Desde el sistema se crea y proporciona al usuario un token JWT con el que podrá efectuar peticiones con una sesión iniciada.

### Cierre de sesión

Pre-condiciones:

1. El usuario tiene una sesión iniciada. El usuario posee un token JWT en la actualidad que lo autentica.

Flujo:

1. El usuario activa la función de cerrar sesión.
2. Se revoca el token de refresco, quedando la sesión limitada ala vigencia restante del token de acceso.

Post-condiciones:

1. El token JWT de autenticación del usuario se invalida.

### Modificación de datos del usuario (datos del perfil)

### Cambio de correo electrónico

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

### Cambio de contraseña

Pre-condiciones:

1. El usuario tiene una sesión activa. El usuario posee un token JWT válido y vivo con el que autenticarse.

Flujo:

1. El usuario accede a sus datos del perfil.
2. El usuario accede al formulario para modificar sus correo electrónico.
3. El usuario proporciona la nueva contraseña deseada y su contraseña actual para validar el cambio.
4. Ambas contraseñas se envían al sistema. La contraseña actual coincide con la contraseña registrada en la base de datos.
5. Se actualiza el campo de contraseña del usuario asociado al correo electrónico con la nueva contraseña deseada y proporcionada por el usuario.

Alternativa 1. Error. La contraseña actual proporcionada no es correcta:

1. ...
2. ...
3. ...
4. Ambas contraseñas se envían al sistema. La contraseña actual proporcionada no coincide con la contraseña registrada en la base de datos.
5. Se informa al usuario de que la contraseña proporcionada no es correcta.

Post-condiciones:

1. Se encripta la nueva contraseña y se actualiza el registro en la base de datos a este nuevo valor encriptado.

### Eliminación del usuario

Pre-condiciones:

1. El usuario tiene una sesión activa. El usuario posee un tokne JWT válido y vivo con el que autenticarse.

Flujo:

1. El usuario accede a sus datos del perfil.
2. El usuario interactúa con el acceso de [Borrado de cuenta].
3. Se muestra al usuario un aviso mediante el cual se explicitará que el borrado de cuenta es permanente y no se podrá recuperar. Se eliminarán todos los datos asociados a él.
4. Se mostrará una interfaz de elección para que el usuario eliga si quiere seguir con el proceso de borrado de cuenta. La selección predeteminada destacada será [NO, NO QUIERO BORRAR MI CUENTA] para evitar decisiones equivocadas.
5. Se mostrará una segunda interfaz para verificar que el usuario quierre borrar todos sus datos. Se recordará que es una acción permanente e irreversible. La selección predeteminada destacada será [NO, NO QUIERO BORRAR MI CUENTA] para evitar decisiones equivocadas.

Alternativa 1. Cancelación del proceso:

1. ...
2. ...
3. ...
4. Se mostrará una interfaz de elección para que el usuario eliga si quiere seguir con el proceso de borrado de cuenta. La selección predeteminada destacada será [NO, NO QUIERO BORRAR MI CUENTA] para evitar decisiones equivocadas.
5. El usuario decide que no desea borrar la cuenta, el proceso se cancela.

Alternativa 2. Cancelación del proceso:

1. ...
2. ...
3. ...
4. ...
5. Se mostrará una segunda interfaz para verificar que el usuario quiere borrar todos sus datos. Se recordará que es una acción permanente e irreversible. La selección predeterminada destacada será [NO, NO QUIERO BORRAR MI CUENTA] para evitar decisiones equivocadas.
6. El usuario decide que no desea borrar la cuenta en la segunda verificación, el proceso se cancela.

Post-condiciones:

1. El sistema se actualiza borrando toda la información asociada a ese correo electrónico identificador que se pueda encontrar en las bases de datos del sistema.
2. El sistema invalida el token JWT de autenticación mediante le cual se efectuó la eliminación de la cuenta.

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
