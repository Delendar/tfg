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
2. La contraseña proporcionada y encriptada debe de tener el mismo valor que la contraseña encriptada recuperada de base de datos relacionada al correo recuperado de la base de datos.

**Acciones del sistema (salidas)**:



**Trazabilidad**:

## Plantilla

**ID**: RN-
**Nombre**:
**Categoría**:
**Descripción**:

**Condiciones de validación (Lógica --)**:

**Acciones del sistema (salidas)**:

**Trazabilidad**:
