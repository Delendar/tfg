# Especificación: sesiones JWT y tokens de refresco

Fecha: 2026-08-24
Estado: **diseñado, sin implementar**. Reemplaza la sección «Sesion JWT» de
[docs/arquitectura-de-datos.md](/docs/arquitectura-de-datos.md), que queda obsoleta cuando esto se
implemente.

## Objetivo

Dar soporte de datos a la sesión de usuario: un JWT de acceso de vida corta que no toca la base de
datos, y un token de refresco persistido, rotatorio y revocable que es lo único que permite cerrar
sesión de verdad, echar a un atacante y cumplir las post-condiciones de
[CU-03](/docs/especificacion-funcional.md#cu-03-cierre-de-sesión),
[CU-04](/docs/especificacion-funcional.md#cu-04-cambio-de-contraseña) y
[CU-05](/docs/especificacion-funcional.md#cu-05-borrado-de-cuenta).

### El problema del diseño actual

La sección «Sesion JWT» describe una tabla `sessions` con `token_id`, `user_id`, `token_hash`,
`expires_at` y `revoked_at`. Es de las partes más antiguas del documento y se ha quedado atrás
respecto a las convenciones que el resto del esquema ya cumple:

1. **Sin `ON DELETE`.** El resto de claves ajenas lo declara explícitamente;
   [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta) exige borrado físico y aquí no está
   escrito.
2. **PK incoherente con la convención.** `sessions` debe dar `session_id`, no `token_id`
   ([EC-20.12](/docs/CODING_STANDARDS.md)).
3. **`token_hash` sin algoritmo definido**, y con un `varchar(200)` que no corresponde a ninguna
   codificación concreta.
4. **El índice de `token_hash` no es único**, siendo la clave de búsqueda del refresco.
5. **No hay rotación.** Sin encadenamiento entre tokens, «revocable» se queda corto: un token
   robado es indistinguible de uno legítimo hasta que caduca.
6. **No hay purga.** Las sesiones caducadas y revocadas crecen sin límite.
7. **No hay sección de *queries* no-CRUD**, que el resto de tablas sí tiene.
8. **No existe ninguna regla de negocio de sesión.** RN-20 solo cubre la coincidencia de
   credenciales; nada fija vidas, rotación ni revocación.

## Decisiones tomadas

| Decisión | Elección | Motivo |
|---|---|---|
| Hash del token de refresco | SHA-256 hexadecimal, sin salt | Argon2id no es determinista y rompe la búsqueda por índice; el token es de alta entropía y no hay fuerza bruta que frenar |
| Rotación | En cada refresco, con detección de reuso | Un token canjeado dos veces es la única señal de robo observable desde el servidor |
| Modelo | Dos tablas: `sessions` (familia) y `refresh_tokens` (eslabones) | El tope absoluto pertenece a la sesión, no al token; revocar una familia es un `UPDATE` de una fila |
| Caducidad | Deslizante 7 días, con tope absoluto de 30 desde el login | Sin tope, una cadena robada que se refresque a tiempo vive para siempre |
| Sesiones simultáneas | Varias por usuario, una familia por login | Móvil y portátil a la vez, sin pantalla de gestión ni metadatos |
| Metadatos de dispositivo | **No se guardan** (ni IP ni user-agent) | Sin pantalla de sesiones activas no los usa nadie, y la IP es dato personal que entra en RN-70 |
| Cambio de contraseña | Revoca todas las sesiones **salvo la actual** | Echa a quien tuviera la contraseña vieja sin romper el flujo de CU-04 |
| Borrado de cuenta | `ON DELETE CASCADE` desde `users` | Un token de sesión no aporta nada al recomendador: se borra, no se anonimiza |
| Purga | Diaria, sobre familias caducadas o revocadas hace más de 7 días | Misma infraestructura que el escaneo de precios; ninguna dependencia nueva |
| JWT de acceso | **No se persiste** | Se verifica por firma; persistirlo anularía el motivo de usar JWT |

### Alternativas descartadas

- **Argon2id sobre el token de refresco.** Se analiza aparte, en la sección siguiente: es la duda
  que originó esta especificación.
- **HMAC-SHA256 con clave de servidor** en vez de SHA-256 a secas. Mantiene el determinismo y
  evitaría que un volcado de BBDD en solo lectura permitiese verificar candidatos. Descartado
  porque con 256 bits de entropía el atacante no tiene candidatos que verificar: la ventaja es
  marginal y el precio es una clave más que gestionar, cuya rotación cerraría todas las sesiones
  abiertas de golpe.
- **Una sola tabla con `family_id`.** Obliga a arrastrar el tope absoluto en cada rotación y a
  revocar por `UPDATE` masivo sobre todos los tokens de la familia.
- **`replaced_by_token_id`** encadenando cada token con su sucesor. La detección de reuso ya
  funciona con `used_at`; la cadena solo añadiría material forense que nadie va a consultar.
- **Borrar el token al canjearlo** en vez de marcarlo. Es más limpio, pero destruye justo la
  evidencia que hace posible detectar el reuso: un token borrado y un token que nunca existió son
  indistinguibles.
- **Rotación sin detección de reuso.** Tabla mínima, pero el sistema nunca llega a enterarse de un
  robo.
- **Sesión única por usuario.** Simplifica el esquema al máximo y echa al usuario del móvil cada
  vez que entra en el portátil.
- **Lista negra de JWT de acceso en Redis.** Cerraría la ventana de 15 minutos en la que un token
  de acceso ya emitido sigue siendo válido tras revocar la sesión. Descartado por dependencia nueva
  de infraestructura; se conserva como incremento futuro, ya anotado en CU-03.

## Por qué SHA-256 y no Argon2id

El argumento decisivo no es el coste: **Argon2id rompe la búsqueda por índice**.

Argon2id genera un salt aleatorio por fila, así que el hash **no es determinista**: hashear dos
veces el mismo token da cadenas distintas. Y el token de refresco llega del cliente como un secreto
opaco, sin identificación. Para encontrar su fila habría que elegir entre:

1. **Recorrer la tabla entera** verificando fila a fila. Cada verificación cuesta 19 MB de memoria
   y ~50 ms, multiplicado por todas las sesiones vivas del sistema: un vector de denegación de
   servicio.
2. **Mandar el `token_id` junto al secreto** (`<id>.<secreto>`) para traer una sola fila. Funciona
   —hay librerías que lo hacen— pero complica el formato del token y sigue costando 19 MB y ~50 ms
   **en cada refresco**, que con acceso de 15 minutos es una petición por cuarto de hora y usuario
   activo.

Y todo eso sin comprar nada de seguridad. El coste de Argon2id existe para proteger secretos de
**baja entropía**: una contraseña humana está en un diccionario, y encarecer cada intento es lo
único que frena la fuerza bruta *offline*. Un token de refresco son 32 bytes de un CSPRNG: no hay
diccionario, no hay tabla arcoíris posible sobre 2^256 y ni con un hash instantáneo se puede
invertir. El hash lento encarece la operación legítima y deja igual de imposible la del atacante.

De ahí que el hash tenga que ser determinista, y de ahí SHA-256 hexadecimal con índice único.

**Dos consecuencias que hay que dejar escritas:**

1. [RN-SEG-01](/docs/logica-de-negocio.md#rn-seg-01-hashing-de-contraseñas) §3.1 prohíbe «SHA-256
   simple» sin acotar a qué. Esa prohibición está escrita para contraseñas; hay que acotarla
   explícitamente a contraseñas de usuario o los documentos se contradicen. La distinción es
   correcta y no una excepción de conveniencia: lo que decide el algoritmo es la entropía del
   secreto que se protege.
2. **Aquí no hace falta `CryptographicOperations.FixedTimeEquals`**, y conviene justificarlo en vez
   de copiarlo de RN-SEG-01 por inercia. La comparación la hace el índice de PostgreSQL sobre el
   hash, y una fuga temporal sobre el *hash* no revela el *token*, porque invertir SHA-256 sigue
   siendo inviable. En contraseñas el tiempo constante sí importa porque el candidato es adivinable.

El razonamiento completo queda además en
[información_desarrollo.md](/docs/información_desarrollo.md), sección «Hasheo de tokens de
refresco».

## Modelo de datos

Ninguna de las dos tablas guarda el JWT de acceso. Ese es el punto del diseño: el token de acceso
se verifica por firma sin tocar la base de datos, y lo único persistido es lo que hay que poder
revocar.

### `sessions` *(nueva; sustituye a la tabla «Sesion JWT» anterior)*

La familia: un login, una fila. Vive mientras el usuario siga refrescando y no supere el tope.

| Atributo | Tipo | Clave | Constraints |
|---|---|---|---|
| `session_id` | SERIAL | PK | |
| `user_id` | integer | FK `users` `ON DELETE CASCADE` | NOT NULL |
| `created_at` | timestamptz | | NOT NULL |
| `absolute_expires_at` | timestamptz | | NOT NULL |
| `revoked_at` | timestamptz | | NULL |
| `revoked_reason` | smallint | | NULL |

1. `session_id`. PK subrogada. No se expone al cliente: lo único que este recibe es el secreto
   opaco del token de refresco.
2. `user_id`. `ON DELETE CASCADE` es lo que cumple
   [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta): borrar la cuenta borra físicamente
   las sesiones y, a través de ellas, sus tokens. Aquí no se anonimiza nada — un token de sesión no
   aporta al recomendador y es un dato personal puro.
3. `created_at`. Momento del login; origen del tope absoluto.
4. `absolute_expires_at`. `created_at` + 30 días, **materializado** en vez de calculado al vuelo,
   para que cambiar la política no altere retroactivamente las sesiones ya abiertas.
5. `revoked_at`. NULL significa sesión viva.
6. `revoked_reason`. Enum persistido como `smallint`, igual que `MatchStatus`. En `Domain`:
   `SessionRevocationReason : short { Logout = 0, ReuseDetected = 1, PasswordChanged = 2 }`. No es
   decorativo: distinguir un cierre de sesión normal de un robo detectado es lo que hace
   diagnosticable el sistema y da una cifra concreta que enseñar en la memoria.

Índice en `user_id`, para revocar o listar todas las sesiones de un usuario.

### `refresh_tokens` *(nueva)*

Cada eslabón de la cadena de rotación.

| Atributo | Tipo | Clave | Constraints |
|---|---|---|---|
| `token_id` | SERIAL | PK | |
| `session_id` | integer | FK `sessions` `ON DELETE CASCADE` | NOT NULL |
| `token_hash` | varchar(64) | | NOT NULL, UNIQUE |
| `created_at` | timestamptz | | NOT NULL |
| `expires_at` | timestamptz | | NOT NULL |
| `used_at` | timestamptz | | NULL |

1. `token_id`. PK subrogada, nunca expuesta.
2. `session_id`. `ON DELETE CASCADE`: los tokens acompañan a su familia cuando se purga.
3. `token_hash`. SHA-256 hexadecimal del secreto, 64 caracteres exactos. Índice **UNIQUE**, que es
   a la vez la clave de búsqueda del refresco y la garantía de que no hay colisiones.
4. `created_at`. Momento de emisión.
5. `expires_at`. `created_at` + 7 días, **recortado** al `absolute_expires_at` de su sesión: un
   token nunca puede sobrevivir a su familia.
6. `used_at`. Momento del canje; NULL mientras no se haya usado. Es el mecanismo entero de
   detección de reuso, y por eso los tokens canjeados no se borran: se marcan.

### El secreto que ve el cliente

32 bytes de `RandomNumberGenerator`, codificados en Base64Url: 43 caracteres. Es lo único que sale
del servidor y no se guarda en ninguna parte. Nunca aparece en *logs*, trazas de error ni
parámetros de URL.

### *Queries* no-CRUD

Query 1 - Canjear un token de refresco.
Datos entrantes: `token_hash`.
Datos salientes: `user_id` & `session_id` & el veredicto (válido / caducado / ya usado / familia
revocada). Búsqueda por el índice único de `token_hash`, con *join* a `sessions`; un token es
válido si `used_at IS NULL`, `expires_at` > ahora, `sessions.revoked_at IS NULL` y
`absolute_expires_at` > ahora.

Query 2 - Marcar un token como canjeado.
Datos entrantes: `token_id`.
`UPDATE refresh_tokens SET used_at = now() WHERE token_id = ... AND used_at IS NULL`. La condición
en el `WHERE` no es redundante: es lo que hace atómico el canje frente a dos peticiones
simultáneas (ver «Casos límite»).

Query 3 - Revocar una familia.
Datos entrantes: `session_id` & `revoked_reason`.

Query 4 - Revocar todas las sesiones de un usuario salvo una.
Datos entrantes: `user_id` & `session_id` a conservar & `revoked_reason`. La usa el cambio de
contraseña.

Query 5 - Purga.
`DELETE FROM sessions` donde `absolute_expires_at` < ahora, o `revoked_at` < ahora − 7 días. El
`CASCADE` arrastra los tokens.

### Purga

Ninguna de las dos tablas se limpia sola. Se ejecuta a diario desde el mismo `BackgroundService`
ya decidido para el escaneo de precios, sin infraestructura nueva. Se retienen 7 días las familias
revocadas para poder diagnosticar un incidente de reuso después de que ocurra; pasado ese plazo,
una familia revocada no aporta nada.

## El ciclo de vida de la sesión

### Inicio de sesión (CU-02)

Validadas las credenciales por
[RN-20.2](/docs/logica-de-negocio.md#202-coincidencia-de-credenciales), se crea una fila en
`sessions` con `absolute_expires_at` a 30 días y su primer `refresh_tokens` a 7 días. Se devuelven
el JWT de acceso (15 min) y el secreto del token de refresco. Cada login abre una familia nueva:
las anteriores no se tocan.

### Refresco

El cliente presenta el secreto cuando su token de acceso caduca. El servidor lo hashea, busca por
el índice único y aplica las cuatro condiciones de la Query 1. Si el token es válido: se marca
`used_at`, se emite uno nuevo en la misma familia y se devuelve junto a un JWT de acceso nuevo. El
`expires_at` del nuevo token es `now()` + 7 días recortado al `absolute_expires_at` de la familia,
de modo que la sesión se desliza pero nunca pasa del tope.

### Detección de reuso

Si llega un token cuyo `used_at` ya está relleno, ese token se canjeó antes: o lo tiene el
atacante, o lo tiene el usuario legítimo, y desde el servidor no hay forma de saber cuál. Se
revoca la familia entera con `ReuseDetected` y ambos se quedan fuera. Es el comportamiento
correcto: ante una sesión comprometida, echar a los dos y obligar a reautenticarse.

### Cierre de sesión (CU-03)

Revoca **solo la familia actual**, con `Logout`. Las demás sesiones del usuario siguen abiertas:
cerrar sesión en el portátil no debe cerrarla en el móvil.

### Cambio de contraseña (CU-04)

Revoca **todas las sesiones del usuario salvo aquella desde la que se hace el cambio**, con
`PasswordChanged`. El objetivo de la regla es echar a quien tuviera la contraseña vieja, y quien la
está cambiando ya ha demostrado conocer la actual en el paso 7 de CU-04. Revocar también la suya
contradiría los pasos 9 y 10 del caso de uso, que le llevan a su perfil y le muestran el mensaje de
éxito.

### Borrado de cuenta (CU-05)

El `ON DELETE CASCADE` de `user_id` borra las familias y sus tokens dentro de la misma transacción
atómica que exige [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta).

### El límite conocido

Un JWT de acceso ya emitido sigue siendo válido hasta caducar, se haya revocado la sesión o no. Es
una ventana de hasta 15 minutos, y es la contrapartida de no consultar la base de datos en cada
petición autenticada. RN-70.2 ya lo asume explícitamente; cerrarla exigiría la lista negra en Redis
que CU-03 anota como incremento futuro.

## Errores y casos límite

- **Refresco con token inexistente, caducado o de familia revocada.** Misma respuesta en los tres
  casos: 401 en el formato de [EC-50.1](/docs/CODING_STANDARDS.md), sin distinguir el motivo. El
  cliente borra su sesión y lleva al login. Distinguirlos le diría a un atacante si un token
  existe.
- **Dos refrescos simultáneos del mismo cliente.** Es el caso límite real de este diseño: dos
  pestañas abiertas cuyo token de acceso caduca a la vez presentan el mismo secreto, y el segundo
  parece un reuso. Se resuelve en dos capas. En servidor, el canje es atómico —el `AND used_at IS
  NULL` de la Query 2 hace que solo una de las dos peticiones afecte a una fila— así que nunca se
  emiten dos cadenas divergentes. En cliente, la capa de TanStack Query serializa los refrescos
  (*single-flight*): una sola petición de refresco en vuelo, y las demás esperan su resultado. Se
  asume que un cliente que no coopere puede provocar una revocación por falso positivo; es
  preferible a relajar la detección con una ventana de gracia, que abriría un hueco real de reuso.
- **Reloj y zonas horarias.** Todas las fechas son `timestamptz` y se comparan contra `now()` del
  servidor. Ninguna lógica depende de la hora del cliente.
- **Usuario sin verificar.** Fuera del alcance: `is_verified` no interviene hoy en RN-20.2 y esta
  especificación no lo cambia.

### Lo que este diseño deliberadamente no cubre

- **El transporte del token de refresco** (cookie `HttpOnly` frente a cuerpo de la respuesta con
  almacenamiento en cliente). Es una decisión de la capa de API con implicaciones de CSRF y XSS que
  no afecta al esquema. **Decidida el 25/08/2026**, después de escribir esta especificación: cookie
  `HttpOnly` para el de refresco y cuerpo de la respuesta para el de acceso, con la justificación y
  sus consecuencias en [stack_tech.md](/docs/stack_tech.md#transporte-del-token-de-refresco).
- **Pantalla de sesiones activas** y los metadatos que necesitaría.
- **Lista negra de JWT de acceso.**
- **Recuperación de contraseña por correo**, que necesitaría su propia tabla de tokens de un solo
  uso. Cuando se especifique, RN-SEG-02 le sirve tal cual: mismo tipo de secreto, mismo
  tratamiento.
- **Límite de sesiones simultáneas por usuario.**

## Impacto en los documentos

- [arquitectura-de-datos.md](/docs/arquitectura-de-datos.md): la sección «Sesion JWT» se reescribe
  entera como «Sesiones y tokens de refresco», con las dos tablas, los `ON DELETE`, los índices,
  las cinco *queries* y la purga.
- [logica-de-negocio.md](/docs/logica-de-negocio.md):
  - **RN-SEG-01 se acota a contraseñas de usuario**: nombre, descripción general y la prohibición
    §3.1, más una frase de alcance que remita a RN-SEG-02 para los secretos de alta entropía.
  - **RN-SEG-02, nueva**: generación y almacenamiento de tokens de refresco.
  - **RN-20.3, nueva**: emisión de sesión y las tres vidas (15 min / 7 días / 30 días).
  - **RN-20.4, nueva**: refresco, rotación y detección de reuso.
  - **RN-20.5, nueva**: revocación de sesión y el alcance de cada uno de los tres motivos.
  - **RN-70.4, nueva**: purga de sesiones caducadas. Va en la decena de retención, no en RN-20: es
    política de retención de datos, no de autenticación.
  - **RN-70.2 se retoca**: dice «sus refresh tokens» y ahora son dos tablas.
- [especificacion-funcional.md](/docs/especificacion-funcional.md):
  - **CU-02**: post-condiciones ampliadas con la creación de la sesión y la emisión de los dos
    tokens.
  - **CU-03**: el paso 3 dice hoy «el sistema revoca el token JWT del usuario en el cliente», que
    no especifica nada verificable; pasa a ser la revocación de la familia en servidor.
  - **CU-04**: post-condición nueva de revocación de las demás sesiones.
  - **CU-05**: la post-condición nombra las dos tablas.
- **No se añade un `CU-07 Refresco de sesión`.** El refresco no lo inicia ningún actor: lo dispara
  el cliente cuando caduca el token de acceso, sin intervención del usuario. Meterlo como caso de
  uso desdibujaría lo que la palabra significa en el resto del documento; su lógica vive en
  RN-20.4, referenciada desde las post-condiciones de CU-02.

## Impacto en el código

Nada de esto está implementado. Lo que la implementación añadirá:

- `Tfg.Domain/Sessions/`: `Session`, `RefreshToken` y el enum `SessionRevocationReason`, POCOs sin
  dependencias de EF Core.
- `Tfg.Infrastructure/Persistence/Configurations/`: `SessionConfiguration` y
  `RefreshTokenConfiguration`, con el índice único sobre `token_hash` y los `ON DELETE`.
- `IAppDbContext`: dos `DbSet` nuevos, `Sessions` y `RefreshTokens`.
- Un puerto en `Application` para generar y hashear el secreto, con su implementación en
  `Infrastructure/Identity/`, al lado de `Argon2PasswordHasher`.
- Migración `AddSessions`, generada con `-o Persistence/Migrations`.
- La purga, dentro del `BackgroundService` del escaneo de precios.

## Pruebas

Según [EC-60.1](/docs/CODING_STANDARDS.md), hay test obligatorio en las reglas `RN-NN`
implementadas en `Domain`. Aquí eso son:

- **RN-20.3**: el `expires_at` del token se recorta al `absolute_expires_at` de la familia.
- **RN-20.4**: las cuatro condiciones de validez del canje, cada una fallando por separado, y que
  un token con `used_at` relleno revoca la familia entera.
- **RN-20.5**: cada motivo revoca el alcance que le corresponde — `Logout` solo la familia actual,
  `PasswordChanged` todas menos la actual.
- **RN-SEG-02**: que el hash almacenado es determinista y de 64 caracteres, y que el secreto
  generado no se repite.

Queda prohibido por [EC-60.2](/docs/CODING_STANDARDS.md) probar la configuración fluida de EF Core,
los DTO de los *endpoints* de autenticación y el `ON DELETE CASCADE`, que es comportamiento de
PostgreSQL y no código propio.
