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

1. Se eliminan físicamente, por ser datos personales sin uso estadístico: la entrada de `users`, sus refresh tokens, sus suscripciones a puntos de venta, las referencias de los planos que tuviera guardados en [Tu Biblioteca] y sus upvotes.
2. Se anonimizan poniendo a NULL la referencia al autor: las listas de la compra de las que era autor y los planos de los que era propietario.
3. A las listas de la compra del usuario se les aplica antes el umbral de [RN-70.3](#703-desactivación-de-una-lista-de-la-compra): las que no aportan nada al recomendador se eliminan en lugar de anonimizarse.

**Acciones del sistema (salidas)**:

- El upvote se elimina y no se anonimiza porque es una opinión atribuida a una persona: sin autor no se puede garantizar que un par plano-POI no acumule votos de la misma cuenta. La valoración de los pares afectados baja en consecuencia, y es el comportamiento correcto.
- El plano se anonimiza y no se elimina porque otros usuarios pueden tenerlo importado en su biblioteca. Un plano con `owner_id` NULL no lo puede modificar nadie.
- La operación es atómica: un borrado parcial dejaría datos personales huérfanos. Si falla cualquier paso no se aplica ninguno y el error se devuelve según [EC-50.1](/docs/CODING_STANDARDS.md).
- Al eliminarse los refresh tokens la sesión queda cerrada. Un JWT de acceso ya emitido sigue siendo válido hasta caducar, límite conocido y asumido del diseño de sesión.

**Trazabilidad**:

- CU-05 Borrado de cuenta.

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

## RN-SEG

### RN-SEG-01 Hashing de contraseñas

**ID**: RN-SEG-01
**Nombre**: Protección, Hashing y Almacenamiento Seguro de Contraseñas
**Categoría**: Seguridad Criptográfica y Protección de Datos

#### Descripción general

El sistema jamás almacenará, procesará o transmitirá contraseñas en texto plano ni utilizará algoritmos de cifrado reversibles. Toda contraseña proporcionada por un usuario durante la creación de cuenta o actualización de credenciales debe ser transformada de manera irreversible mediante el uso del algoritmo `Argon2id`.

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
   1. No usar funciones hash obsoletas o rápidas: queda prohibido el uso de `MD5`, `SHA-1` o `SHA-256` simple.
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

## Plantilla

**ID**: RN-
**Nombre**:
**Categoría**:
**Descripción**:

**Condiciones de validación (Lógica --)**:

**Acciones del sistema (salidas)**:

**Trazabilidad**: