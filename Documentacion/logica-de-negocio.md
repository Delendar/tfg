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