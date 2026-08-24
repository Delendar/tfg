# Modelado de datos de sesiones y tokens de refresco — Plan de implementación

> **Para agentes ejecutores:** SUB-SKILL OBLIGATORIA: usa
> `superpowers:subagent-driven-development` (recomendada) o
> `superpowers:executing-plans` para ejecutar este plan tarea a tarea. Los pasos
> usan sintaxis de casilla (`- [ ]`) para el seguimiento.

**Objetivo:** dejar escrita en los documentos normativos y creada en PostgreSQL la base de datos de
la sesión de usuario —`sessions` y `refresh_tokens`—, verificada con las cinco consultas reales que
la lógica de negocio va a ejecutar, sin escribir todavía ni un manejador ni un controlador.

**Arquitectura:** las dos tablas se especifican primero en `arquitectura-de-datos.md`,
`logica-de-negocio.md` y `especificacion-funcional.md`, porque EC-10.1 dice que la especificación
manda sobre el código; solo después se transcriben a entidades POCO en `Tfg.Domain` y a
configuraciones con API fluida en `Tfg.Infrastructure`, de donde sale una única migración generada.
El cierre del plan es un script SQL que ejecuta el canje, la detección de reuso, las dos
revocaciones y la purga contra datos de prueba.

**Stack:** C# / .NET 9, EF Core 9 con `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.4,
`EFCore.NamingConventions` 9.0.0, PostgreSQL 18.

**Spec:** [`docs/superpowers/specs/2026-08-24-sesiones-y-tokens-de-refresco-design.md`](/docs/superpowers/specs/2026-08-24-sesiones-y-tokens-de-refresco-design.md)

## Alcance: este plan es la etapa 1 de dos

Pediste separar el modelado de datos del desarrollo de las funcionalidades, con una etapa que
establezca las bases antes de construir encima. Así queda:

| | Etapa 1 — **este plan** | Etapa 2 — plan aparte |
|---|---|---|
| **Qué** | Documentos normativos + esquema en PostgreSQL | Autenticación funcionando de punta a punta |
| **Entrega** | Dos tablas migradas y verificadas con las consultas reales | Login, refresco, cierre de sesión y revocación |
| **Toca** | `docs/`, `Tfg.Domain`, `Tfg.Infrastructure`, `Backend/scripts/` | `Tfg.Application`, `Tfg.Api`, `Tfg.Infrastructure/Identity` |
| **Tests** | Ninguno, y es deliberado (ver más abajo) | Los obligatorios de EC-60.1 para RN-20.3, 20.4, 20.5 y RN-SEG-02 |

**La etapa 2 no se detalla aquí, y no es un olvido.** Depende de tres decisiones que la
especificación de diseño deja abiertas a propósito —la primera de ellas, el transporte del token de
refresco— y EC-80.2 me prohíbe inventármelas. Están enumeradas al final, en «La etapa 2», con lo
que hay que decidir antes de poder escribir ese plan.

**Este plan no cierra el modelado de datos de todo el proyecto**, solo el de la sesión. Lo que
queda pendiente y por qué está también al final, en «Lo que falta para tener modelado todo el
proyecto».

## Restricciones globales

Se copian del proyecto y aplican a **todas** las tareas.

- **EC-10.1** La especificación manda sobre el código. Por eso las tareas 1 a 3 van antes que la 4.
- **EC-10.3** Identificadores en inglés, comentarios en español.
- **EC-20.5** Los booleanos se prefijan con `is`, `has`, `should` o `can`.
- **EC-20.6** Un tipo público por fichero, con el mismo nombre.
- **EC-20.7** La línea no pasa de 100 columnas.
- **EC-20.10** `Nullable` estricto: ya activado en `Backend/Directory.Build.props`.
- **EC-20.12** C#: 4 espacios, `PascalCase`, comilla doble. PostgreSQL: `snake_case`, generado por
  `EFCore.NamingConventions`; **nunca** se escribe a mano un `HasColumnName` salvo cuando el nombre
  de la propiedad y el de la columna difieren de verdad. Aquí no difieren en ninguna de las dos
  tablas: no hay ni un `HasColumnName` en este plan.
- **EC-30.1** `///` en español en todo miembro público de `Domain` y `Application`. Es obligatorio:
  `GenerateDocumentationFile` está activo y `TreatWarningsAsErrors` convierte CS1591 en error.
- **EC-30.4** El código que implementa una regla de negocio cita su `RN-NN`.
- **EC-40.1** `Tfg.Domain` no referencia EF Core. Si aparece en `Domain` un `using` de
  `Microsoft.EntityFrameworkCore`, la arquitectura se ha roto.
- **EC-60.2** **Están prohibidos los tests de la configuración fluida de EF Core** y los del
  `ON DELETE CASCADE`, que es comportamiento de PostgreSQL y no código propio.
- **EC-60.3** No se añaden tests por iniciativa propia.
- **EC-70.4** Mensajes de commit en español, citando el `CU` o la `RN` cuando aplique.
- **EC-80.3** Ninguna dependencia nueva. Este plan no instala ni un paquete.
- **Convención de trazabilidad**: al añadir una regla, se añade el `CU` a su Trazabilidad; al tocar
  un caso de uso, se enlazan las `RN` que invoca. Los enlaces son rutas absolutas desde la raíz
  (`/docs/logica-de-negocio.md#...`). **Los enlaces ya escritos que apunten a `/Documentacion/` hay
  que corregirlos al tocarlos**: esa ruta ya no existe.
- Un `dotnet build tfgapp.sln` sin avisos es parte de terminar cada tarea de código, no un extra.
  `TreatWarningsAsErrors` está activo: un aviso es un error de compilación.
- **Todo `DateTimeOffset` que se guarde tiene que estar en UTC.** Npgsql mapea `DateTimeOffset` a
  `timestamptz` solo con desplazamiento cero; con cualquier otro lanza excepción al escribir. Es la
  razón de usar `DateTimeOffset.UtcNow` y nunca `Now`.

## Cómo se verifica este plan

**Este plan no lleva ni un solo test automático, igual que el de los cimientos del catálogo, y por
el mismo motivo.** EC-60.1 fija tres sitios donde el test es obligatorio —reglas `RN` implementadas
en `Domain`, invariantes del plano, y parseo de formatos externos— y aquí no hay ninguno de los
tres: las reglas RN-20.3, RN-20.4 y RN-20.5 se **escriben** en esta etapa pero se **implementan** en
la etapa 2, y es allí donde llevan sus tests obligatorios. Probar en esta etapa la configuración
fluida de EF Core está expresamente prohibido por EC-60.2.

El ciclo de rojo-verde se sustituye por otro igual de observable:

| En vez de | Aquí se hace |
|---|---|
| Escribir el test que falla | Escribir la entidad y su configuración |
| Verlo fallar | `dotnet build tfgapp.sln` y leer el error |
| Implementar | Corregir hasta que compile limpio |
| Verlo pasar | `dotnet ef migrations script` y **leer el SQL generado** |
| Refactorizar | Aplicar a la base de datos real y comprobarlo con `psql` |

La tarea 6 cierra el plan ejecutando contra datos de prueba las cinco consultas no-CRUD del diseño,
más la detección de reuso y el `CASCADE`. Ese es el test de verdad de esta etapa: un esquema que
compila y migra puede seguir estando mal; uno sobre el que el canje es atómico, el reuso se detecta
y el borrado en cascada limpia las dos tablas, no.

## Cobertura de la especificación

Cada sección de la especificación de diseño, y dónde se cumple:

| Sección de la spec | Dónde |
|---|---|
| Modelo de datos: `sessions` y `refresh_tokens` | Tareas 1, 4 y 5 |
| Enum `SessionRevocationReason` | Tarea 4 |
| Las cinco *queries* no-CRUD | Tarea 1 (escritas), tarea 6 (ejecutadas) |
| Purga diaria | Tarea 1 y RN-70.4 (tarea 2); su implementación, etapa 2 |
| RN-SEG-01 acotada a contraseñas | Tarea 2 |
| RN-SEG-02, RN-20.3, RN-20.4, RN-20.5, RN-70.4 | Tarea 2 |
| Retoque de RN-70.2 | Tarea 2 |
| CU-02, CU-03, CU-04, CU-05 | Tarea 3 |
| Decisión de no crear un `CU-07 Refresco de sesión` | Tarea 3, paso 1 |
| Entidades, configuraciones y migración `AddSessions` | Tareas 4 y 5 |
| Puerto de generación y hasheo del secreto | **Etapa 2** |
| Dos `DbSet` en `IAppDbContext` | **Etapa 2** |
| Purga dentro del `BackgroundService` | **Etapa 2** |
| Pruebas de RN-20.3, RN-20.4, RN-20.5 y RN-SEG-02 | **Etapa 2** |

**Los cuatro últimos se aplazan a propósito, no se pierden.** El puerto de hasheo y los `DbSet` en
`IAppDbContext` no tienen ni un consumidor hasta que existan los manejadores; publicarlos ahora
sería una abstracción sin uso, que es justo lo que prohíbe EC-10.2 («ninguna abstracción sin dos
usos reales») y lo que ya se decidió en el plan del catálogo, donde los `DbSet` se quedaron en
`AppDbContext` y no subieron a la interfaz. Los tests van con el código que prueban.

## Estructura de ficheros

| Fichero | Responsabilidad |
|---|---|
| `Backend/src/Tfg.Domain/Sessions/Session.cs` | La familia de sesión: un login, una fila |
| `Backend/src/Tfg.Domain/Sessions/RefreshToken.cs` | Un eslabón de la cadena de rotación |
| `Backend/src/Tfg.Domain/Sessions/SessionRevocationReason.cs` | Por qué se revocó una familia |
| `Backend/src/Tfg.Infrastructure/Persistence/Configurations/SessionConfiguration.cs` | `sessions`: FK con `CASCADE`, índice de `user_id` |
| `Backend/src/Tfg.Infrastructure/Persistence/Configurations/RefreshTokenConfiguration.cs` | `refresh_tokens`: `varchar(64)`, índice UNIQUE |
| `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs` | Dos `DbSet` nuevos |
| `Backend/src/Tfg.Infrastructure/Persistence/Migrations/*_AddSessions.cs` | Generada, no escrita a mano |
| `Backend/scripts/verificacion-sesiones.sql` | Las cinco consultas contra datos de prueba |

Un directorio nuevo en `Domain`, `Sessions/`, hermano de `Users/`. La sesión no es un dato del
usuario sino un artefacto de la autenticación con su propio ciclo de vida, y meterla en `Users/`
mezclaría dos cosas que se tocan por motivos distintos.

---

## Tarea 1: El esquema en `arquitectura-de-datos.md`

**Por qué va primero:** la sección «Sesion JWT» de ese documento es de las más antiguas del
repositorio y describe una tabla que la especificación de diseño ya sustituyó. Si se escriben las
entidades antes de arreglarla, el documento normativo del proyecto —del que se escribe la memoria
del TFG— queda contradiciendo al código desde el primer commit.

**Ficheros:**
- Modificar: `docs/arquitectura-de-datos.md` (sección «Sesion JWT», hoy líneas 17-32)
- Modificar: `docs/file_structure.md` (árbol de `Tfg.Domain`)

**Interfaces:**
- Consume: la sección «Modelo de datos» de la especificación de diseño.
- Produce: la definición normativa de `sessions` y `refresh_tokens` que la tarea 4 transcribe a C#,
  y las cinco *queries* que la tarea 6 ejecuta.

- [ ] **Paso 1: Sustituir entera la sección «Sesion JWT»**

Borrar desde `## Sesion JWT` hasta la línea anterior a `## Usuario`, y poner en su lugar:

````markdown
## Sesiones y tokens de refresco

Dos tablas sostienen la sesión de usuario. Ninguna de las dos guarda el JWT de acceso: ese se
verifica por firma y no toca la base de datos. Lo único que se persiste es lo que hay que poder
revocar. Ver [RN-20.3](/docs/logica-de-negocio.md#203-emisión-de-sesión),
[RN-20.4](/docs/logica-de-negocio.md#204-refresco-y-rotación-del-token-de-refresco) y
[RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión).

tabla [sessions]

La familia: un inicio de sesión, una fila. Vive mientras el usuario siga refrescando y no supere el
tope absoluto.

1. `session_id`. Tipo de dato: serial. PK. Identificador subrogado; no se expone nunca al cliente,
   que solo recibe el secreto opaco del token de refresco.
2. `user_id`. Tipo de dato: int. FK a [users](#usuario) con `ON DELETE CASCADE`. NOT NULL. El
   `CASCADE` es lo que cumple [RN-70.2](/docs/logica-de-negocio.md#702-borrado-de-cuenta): borrar
   la cuenta borra físicamente las sesiones y, a través de ellas, sus tokens. Aquí no se anonimiza
   nada, porque una sesión no aporta al recomendador y es un dato personal puro.
3. `created_at`. Tipo de dato: timestamp with time zone. NOT NULL. Momento del inicio de sesión y
   origen del tope absoluto.
4. `absolute_expires_at`. Tipo de dato: timestamp with time zone. NOT NULL. `created_at` + 30 días,
   materializado en vez de calculado al vuelo, para que cambiar la política no altere
   retroactivamente las sesiones ya abiertas.
5. `revoked_at`. Tipo de dato: timestamp with time zone. NULL significa sesión viva.
6. `revoked_reason`. Tipo de dato: smallint(int2). NULL mientras la sesión esté viva. Enum
   persistido como entero, igual que `match_status`: 0 cierre de sesión, 1 reuso detectado, 2
   cambio de contraseña. Distinguir un cierre de sesión normal de un robo detectado es lo que hace
   diagnosticable el sistema.

Por razones de velocidad de respuesta se crea un índice para el siguiente atributo:

- `user_id`, para revocar o listar de una vez todas las sesiones de un usuario.

tabla [refresh_tokens]

Cada eslabón de la cadena de rotación. Un token se canjea una sola vez y emite a su sucesor.

1. `token_id`. Tipo de dato: serial. PK. Identificador subrogado, nunca expuesto.
2. `session_id`. Tipo de dato: int. FK a [sessions](#sesiones-y-tokens-de-refresco) con
   `ON DELETE CASCADE`. NOT NULL. Los tokens acompañan a su familia cuando esta se purga o se borra
   la cuenta.
3. `token_hash`. Tipo de dato: varchar(64). NOT NULL, UNIQUE. SHA-256 hexadecimal del secreto: 64
   caracteres exactos. Sin salt, porque el hash tiene que ser determinista para poder buscarse por
   índice; la justificación completa está en
   [RN-SEG-02](/docs/logica-de-negocio.md#rn-seg-02-generación-y-almacenamiento-de-tokens-de-refresco).
4. `created_at`. Tipo de dato: timestamp with time zone. NOT NULL. Momento de emisión.
5. `expires_at`. Tipo de dato: timestamp with time zone. NOT NULL. `created_at` + 7 días,
   **recortado** al `absolute_expires_at` de su sesión: un token nunca puede sobrevivir a su
   familia.
6. `used_at`. Tipo de dato: timestamp with time zone. Momento del canje; NULL mientras no se haya
   usado. Es el mecanismo entero de detección de reuso, y por eso los tokens canjeados no se
   borran: se marcan. Un token borrado y un token que nunca existió son indistinguibles.

El índice UNIQUE de `token_hash` es a la vez la clave de búsqueda del refresco y la garantía de que
no hay colisiones.

El secreto que ve el cliente son 32 bytes de un generador criptográfico, codificados en Base64Url:
43 caracteres. Es lo único que sale del servidor y no se guarda en ninguna parte.

Queries útiles:
Query 1 - Canjear un token de refresco. JOIN [sessions](#sesiones-y-tokens-de-refresco) por
`session_id`. Un token es válido si `used_at` IS NULL, `expires_at` > ahora, `sessions.revoked_at`
IS NULL y `sessions.absolute_expires_at` > ahora.
Datos entrantes: `token_hash`
Datos salientes: `user_id` & `session_id` & `token_id` & el veredicto de validez
Query 2 - Marcar un token como canjeado.
Datos entrantes: `token_id`
Datos salientes: void. `UPDATE refresh_tokens SET used_at = now() WHERE token_id = ... AND used_at
IS NULL`. La condición del `WHERE` no es redundante: es lo que hace atómico el canje frente a dos
peticiones simultáneas.
Query 3 - Revocar una familia.
Datos entrantes: `session_id` & `revoked_reason`
Datos salientes: void.
Query 4 - Revocar todas las sesiones de un usuario salvo una. La usa el cambio de contraseña.
Datos entrantes: `user_id` & `session_id` a conservar & `revoked_reason`
Datos salientes: void.
Query 5 - Purga de sesiones. Elimina las familias con `absolute_expires_at` < ahora o con
`revoked_at` anterior a hace 7 días. El `CASCADE` arrastra sus tokens. Ver
[RN-70.4](/docs/logica-de-negocio.md#704-purga-de-sesiones-caducadas).
Datos entrantes: void
Datos salientes: void
````

- [ ] **Paso 2: Añadir el directorio `Sessions/` a `file_structure.md`**

En el árbol de `Tfg.Domain`, justo debajo de la línea de `Users/`:

```text
│   │   ├── Sessions/               # Session, RefreshToken, SessionRevocationReason (RN-20.3/4/5)
```

- [ ] **Paso 3: Comprobar que no queda ninguna referencia a la tabla vieja ni ningún enlace roto**

```bash
grep -n "token_id\|Sesion JWT" docs/arquitectura-de-datos.md
grep -n "/Documentacion/" docs/arquitectura-de-datos.md docs/file_structure.md
```

Esperado del primero: solo la línea de `token_id` como PK de `refresh_tokens`, que es correcta;
ninguna aparición de «Sesion JWT». Esperado del segundo: sin resultados.

- [ ] **Paso 4: Commit**

```bash
git add docs/arquitectura-de-datos.md docs/file_structure.md
git commit -m "Arquitectura de datos de las sesiones y los tokens de refresco"
```

---

## Tarea 2: Las reglas de negocio en `logica-de-negocio.md`

**Ficheros:**
- Modificar: `docs/logica-de-negocio.md`

**Interfaces:**
- Consume: la sección «Impacto en los documentos» de la especificación de diseño.
- Produce: RN-20.3, RN-20.4, RN-20.5, RN-70.4 y RN-SEG-02, que la tarea 3 enlaza desde los casos de
  uso y que la etapa 2 implementa con sus tests obligatorios.

- [ ] **Paso 1: Acotar RN-SEG-01 a las contraseñas de usuario**

Tres cambios en la regla que ya existe. Sin ellos los documentos se contradicen: §3.1 prohíbe
«SHA-256 simple» sin decir para qué, y el diseño de la sesión usa exactamente eso.

Primero, el nombre:

```markdown
**Nombre**: Protección, Hashing y Almacenamiento Seguro de Contraseñas de Usuario
```

Segundo, al final de «Descripción general», añadir este párrafo:

```markdown
**Alcance**: esta regla se aplica exclusivamente a las **contraseñas de usuario**, que son secretos
de baja entropía elegidos por una persona. Los secretos de alta entropía generados por el propio
sistema —los tokens de refresco, y en el futuro los de recuperación de contraseña— se rigen por
[RN-SEG-02](#rn-seg-02-generación-y-almacenamiento-de-tokens-de-refresco), que exige un hash rápido
y determinista. Lo que decide el algoritmo es la entropía del secreto que se protege, no la
importancia del dato.
```

Tercero, la prohibición §3.1:

```markdown
   1. No usar funciones hash obsoletas o rápidas para contraseñas de usuario: queda prohibido el
      uso de `MD5`, `SHA-1` o `SHA-256` simple. La prohibición existe porque una contraseña humana
      está en un diccionario y encarecer cada intento es lo único que frena la fuerza bruta
      *offline*; sobre un secreto de 256 bits generado por el sistema no hay diccionario que
      recorrer, y ahí rige RN-SEG-02.
```

- [ ] **Paso 2: Añadir RN-SEG-02, después de RN-SEG-01 y antes de `## Plantilla`**

````markdown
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
   2. Queda prohibido devolver al cliente el `token_id` o el `session_id`: lo único que sale del
      servidor es el secreto opaco.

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
````

- [ ] **Paso 3: Añadir RN-20.3, RN-20.4 y RN-20.5, al final de `## RN-20 Proceso de Autenticación`**

Van después de la regla 20.2 y antes de `## RN-70 Retención y borrado de datos`.

````markdown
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

**Trazabilidad**:

- CU-03 Cierre de sesión.
- CU-04 Cambio de contraseña.
````

- [ ] **Paso 4: Añadir RN-70.4 al final de `## RN-70 Retención y borrado de datos`**

Va después de la regla 70.3. **En la decena de retención y no en RN-20**: es política de retención
de datos, no de autenticación.

````markdown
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
````

- [ ] **Paso 5: Retocar RN-70.2, que hoy habla de «sus refresh tokens»**

Ahora son dos tablas. En «Condiciones de validación», la condición 1 pasa a decir:

```markdown
1. Se eliminan físicamente, por ser datos personales sin uso estadístico: la entrada de `users`,
   sus sesiones y los tokens de refresco de estas (`sessions` y `refresh_tokens`), sus
   suscripciones a puntos de venta, las referencias de los planos que tuviera guardados en [Tu
   Biblioteca] y sus upvotes.
```

Y en «Acciones del sistema (salidas)», el último punto:

```markdown
- Al eliminarse sus sesiones quedan cerradas todas las del usuario, en todos sus dispositivos. Un
  JWT de acceso ya emitido sigue siendo válido hasta caducar, límite conocido y asumido del diseño
  de sesión ([RN-20.5](#205-revocación-de-sesión)).
```

- [ ] **Paso 6: Comprobar que las cinco reglas nuevas existen y que sus anclas coinciden**

```bash
grep -n "^### 20.3\|^### 20.4\|^### 20.5\|^### 70.4\|^### RN-SEG-02" docs/logica-de-negocio.md
grep -n "SHA-256 simple" docs/logica-de-negocio.md
grep -n "/Documentacion/" docs/logica-de-negocio.md
```

Esperado del primero: cinco líneas. Del segundo: una sola, ya acotada a contraseñas de usuario. Del
tercero: sin resultados.

- [ ] **Paso 7: Commit**

```bash
git add docs/logica-de-negocio.md
git commit -m "RN-20.3, RN-20.4, RN-20.5, RN-70.4 y RN-SEG-02: sesiones y tokens de refresco"
```

---

## Tarea 3: Los casos de uso en `especificacion-funcional.md`

**Ficheros:**
- Modificar: `docs/especificacion-funcional.md` (CU-02, CU-03, CU-04 y CU-05)

**Interfaces:**
- Consume: RN-20.3, RN-20.4, RN-20.5 y RN-SEG-02, escritas en la tarea 2.
- Produce: la trazabilidad cerrada en los dos sentidos, que es lo que exige la convención del
  repositorio.

**No se añade un `CU-07 Refresco de sesión`, y es una decisión, no un descuido.** El refresco no lo
inicia ningún actor: lo dispara el cliente cuando caduca el token de acceso, sin que el usuario haga
nada. Meterlo como caso de uso desdibujaría lo que la palabra significa en el resto del documento.
Su lógica vive en RN-20.4, referenciada desde las post-condiciones de CU-02.

- [ ] **Paso 1: Ampliar las post-condiciones de CU-02**

Sustituir el bloque de post-condiciones, que hoy tiene un solo punto, por:

```markdown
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
```

- [ ] **Paso 2: Corregir el paso 3 y la post-condición de CU-03**

El paso 3 dice hoy «El sistema revoca el token JWT del usuario en el cliente», que no especifica
nada verificable: un JWT no se puede revocar, y menos desde el cliente. Pasa a ser:

```markdown
3. El sistema revoca en servidor la familia de sesión desde la que se pide, con el motivo `Logout`
   ([RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión)), y el cliente descarta su token
   de acceso.
```

Y las post-condiciones:

```markdown
**Post-condiciones**:

1. La familia de sesión queda revocada: su token de refresco deja de poder canjearse y el cliente
   no puede renovar el acceso.
2. Las demás sesiones del usuario siguen abiertas. Cerrar sesión en el portátil no la cierra en el
   móvil.
3. El JWT de acceso ya emitido sigue siendo válido hasta caducar, como máximo 15 minutos. Es un
   límite conocido y asumido, no un fallo; ver
   [RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión).
```

- [ ] **Paso 3: Añadir a CU-04 la revocación de las demás sesiones**

El paso 8 del flujo principal pasa a decir:

```markdown
8. El sistema ejecuta el cambio de contraseña y revoca todas las demás sesiones del usuario
   ([RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión)).
```

Y se añade una post-condición segunda:

```markdown
2. Todas las sesiones del usuario quedan revocadas con el motivo `PasswordChanged`, **salvo aquella
   desde la que se hace el cambio**, que sigue abierta para que el usuario pueda continuar hasta su
   perfil (pasos 9 y 10). Se aplica
   [RN-20.5](/docs/logica-de-negocio.md#205-revocación-de-sesión).
```

- [ ] **Paso 4: Nombrar las dos tablas en la post-condición de CU-05**

En la primera post-condición, «sus tokens de sesión» pasa a ser «sus sesiones y sus tokens de
refresco (`sessions` y `refresh_tokens`)».

- [ ] **Paso 5: Comprobar que la trazabilidad cierra en los dos sentidos**

```bash
grep -n "203-emisión-de-sesión\|204-refresco\|205-revocación" docs/especificacion-funcional.md
grep -n "CU-02\|CU-03\|CU-04" docs/logica-de-negocio.md
grep -n "/Documentacion/" docs/especificacion-funcional.md
```

Esperado del primero: al menos una referencia a RN-20.3 y RN-SEG-02 en CU-02, una a RN-20.5 en
CU-03 y otra en CU-04. Del segundo: CU-02 en la trazabilidad de RN-20.3, RN-20.4 y RN-SEG-02; CU-03
y CU-04 en la de RN-20.5. Del tercero: sin resultados.

- [ ] **Paso 6: Commit**

```bash
git add docs/especificacion-funcional.md
git commit -m "CU-02 a CU-05: sesión revocable en servidor en vez de token descartado en cliente"
```

---

## Tarea 4: Entidades de dominio y configuración de EF Core

**Ficheros:**
- Crear: `Backend/src/Tfg.Domain/Sessions/Session.cs`
- Crear: `Backend/src/Tfg.Domain/Sessions/RefreshToken.cs`
- Crear: `Backend/src/Tfg.Domain/Sessions/SessionRevocationReason.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/SessionConfiguration.cs`
- Crear: `Backend/src/Tfg.Infrastructure/Persistence/Configurations/RefreshTokenConfiguration.cs`
- Modificar: `Backend/src/Tfg.Infrastructure/Persistence/AppDbContext.cs`

**Interfaces:**
- Consume: el esquema normativo escrito en la tarea 1.
- Produce: `Session` (`SessionId`, `UserId`, `CreatedAt`, `AbsoluteExpiresAt`, `RevokedAt`,
  `RevokedReason`), `RefreshToken` (`TokenId`, `SessionId`, `TokenHash`, `CreatedAt`, `ExpiresAt`,
  `UsedAt`) y `SessionRevocationReason` (`Logout` = 0, `ReuseDetected` = 1, `PasswordChanged` = 2).
  La etapa 2 y la migración de la tarea 5 usan exactamente esos nombres.

**Aquí no se escribe «el código que crea las tablas»: eso no existe en EF Core code-first.** Se
escriben dos cosas, en dos proyectos y por dos motivos: la **entidad POCO** en `Tfg.Domain`, que es
un objeto del dominio y no sabe que existe una base de datos (EC-40.1), y la **configuración con
API fluida** en `Tfg.Infrastructure`, que dice cómo se guarda. La migración se genera en la tarea 5.

- [ ] **Paso 1: Crear el enum `SessionRevocationReason`**

Va primero porque `Session` lo usa. `: short` es lo que hace que EF Core lo persista como
`smallint`, igual que `MatchStatus`.

```csharp
namespace Tfg.Domain.Sessions;

/// <summary>
/// Motivo por el que se revocó una familia de sesión (RN-20.5). Se persiste como
/// <c>smallint</c> en la columna <c>sessions.revoked_reason</c>.
/// </summary>
public enum SessionRevocationReason : short
{
    /// <summary>
    /// Cierre de sesión a petición del usuario (CU-03). Alcance: solo esta familia.
    /// </summary>
    Logout = 0,

    /// <summary>Se presentó un token ya canjeado (RN-20.4). Alcance: la familia entera.</summary>
    ReuseDetected = 1,

    /// <summary>
    /// Cambio de contraseña (CU-04). Alcance: todas las del usuario menos la actual.
    /// </summary>
    PasswordChanged = 2,
}
```

- [ ] **Paso 2: Crear la entidad `Session`**

```csharp
namespace Tfg.Domain.Sessions;

/// <summary>
/// Familia de sesión: un inicio de sesión, una fila. Se corresponde con la tabla
/// <c>sessions</c> descrita en <c>docs/arquitectura-de-datos.md</c>.
/// </summary>
/// <remarks>
/// No guarda el JWT de acceso: ese se verifica por firma y no toca la base de datos.
/// Lo único persistido es lo que hay que poder revocar (RN-20.3, RN-20.5). POCO sin
/// dependencias de EF Core: la correspondencia con la tabla se define en
/// <c>Tfg.Infrastructure/Persistence/Configurations/SessionConfiguration.cs</c>.
/// </remarks>
public class Session
{
    /// <summary>
    /// Identificador único autogenerado (<c>session_id</c>). No se expone al cliente.
    /// </summary>
    public int SessionId { get; set; }

    /// <summary>Usuario dueño de la sesión.</summary>
    public int UserId { get; set; }

    /// <summary>Momento del inicio de sesión; origen del tope absoluto.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Tope absoluto de la familia: <see cref="CreatedAt"/> más 30 días (RN-20.3).
    /// Se materializa en vez de calcularse, para que un cambio de política no altere
    /// retroactivamente las sesiones ya abiertas.
    /// </summary>
    public DateTimeOffset AbsoluteExpiresAt { get; set; }

    /// <summary>Momento de la revocación. Nulo mientras la sesión siga viva (RN-20.5).</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Motivo de la revocación. Nulo mientras la sesión siga viva (RN-20.5).</summary>
    public SessionRevocationReason? RevokedReason { get; set; }
}
```

- [ ] **Paso 3: Crear la entidad `RefreshToken`**

```csharp
namespace Tfg.Domain.Sessions;

/// <summary>
/// Un eslabón de la cadena de rotación de una <see cref="Session"/>. Se corresponde
/// con la tabla <c>refresh_tokens</c>.
/// </summary>
/// <remarks>
/// Un token se canjea una sola vez y emite a su sucesor (RN-20.4). Los canjeados no se
/// borran, se marcan con <see cref="UsedAt"/>: borrarlos destruiría la evidencia que hace
/// posible detectar el reuso, porque un token borrado y uno que nunca existió son
/// indistinguibles.
/// </remarks>
public class RefreshToken
{
    /// <summary>
    /// Identificador único autogenerado (<c>token_id</c>). No se expone al cliente.
    /// </summary>
    public int TokenId { get; set; }

    /// <summary>Familia a la que pertenece el token.</summary>
    public int SessionId { get; set; }

    /// <summary>
    /// SHA-256 hexadecimal del secreto, 64 caracteres (RN-SEG-02). Nunca contiene el
    /// secreto en claro, que solo existe en la respuesta que se devuelve al cliente.
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Momento de emisión.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Caducidad: <see cref="CreatedAt"/> más 7 días, recortado al
    /// <see cref="Session.AbsoluteExpiresAt"/> de su familia (RN-20.3). Un token nunca
    /// sobrevive a su familia.
    /// </summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>
    /// Momento del canje; nulo mientras no se haya usado. Es el mecanismo entero de
    /// detección de reuso (RN-20.4).
    /// </summary>
    public DateTimeOffset? UsedAt { get; set; }
}
```

- [ ] **Paso 4: Crear `SessionConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Sessions;
using Tfg.Domain.Users;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="Session"/> con la tabla <c>sessions</c>.
/// </summary>
public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("sessions");

        builder.HasKey(s => s.SessionId);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.AbsoluteExpiresAt).IsRequired();

        // RN-70.2: borrar la cuenta borra físicamente sus sesiones y, por el CASCADE de
        // refresh_tokens, también sus tokens. Aquí no se anonimiza nada: una sesión no
        // aporta al recomendador y es un dato personal puro.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Revocar o listar de una vez todas las sesiones de un usuario (RN-20.5, RN-70.2).
        builder.HasIndex(s => s.UserId);
    }
}
```

- [ ] **Paso 5: Crear `RefreshTokenConfiguration`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tfg.Domain.Sessions;

namespace Tfg.Infrastructure.Persistence.Configurations;

/// <summary>
/// Correspondencia de <see cref="RefreshToken"/> con la tabla <c>refresh_tokens</c>.
/// </summary>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(t => t.TokenId);

        // RN-SEG-02: SHA-256 hexadecimal, 64 caracteres exactos.
        builder.Property(t => t.TokenHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.ExpiresAt).IsRequired();

        // Los tokens acompañan a su familia cuando esta se purga (RN-70.4) o se borra la
        // cuenta (RN-70.2).
        builder.HasOne<Session>()
            .WithMany()
            .HasForeignKey(t => t.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Clave de búsqueda del refresco (RN-20.4) y garantía de que no hay colisiones.
        // El hash es determinista justamente para poder indexarse: ver RN-SEG-02.
        builder.HasIndex(t => t.TokenHash).IsUnique();
    }
}
```

- [ ] **Paso 6: Añadir los dos `DbSet` a `AppDbContext`**

Debajo del `DbSet<User> Users`, para que las tablas de sesión queden juntas con la de usuario:

```csharp
    /// <summary>Tabla <c>sessions</c>: las familias de sesión abiertas (RN-20.3).</summary>
    public DbSet<Session> Sessions => Set<Session>();

    /// <summary>Tabla <c>refresh_tokens</c>: los eslabones de la rotación (RN-20.4).</summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
```

Y el `using` correspondiente, en orden alfabético entre `Tfg.Domain.Pricing` y
`Tfg.Domain.ShoppingLists`:

```csharp
using Tfg.Domain.Sessions;
```

**No se tocan `IAppDbContext` ni `IPasswordHasher`.** Publicar en la interfaz dos `DbSet` que
ningún manejador consume todavía sería una abstracción sin uso; suben allí en la etapa 2, con los
manejadores que los usan.

- [ ] **Paso 7: Compilar**

```bash
dotnet build tfgapp.sln
```

Esperado: `Build succeeded`, **0 avisos y 0 errores**. Un aviso es un error: `TreatWarningsAsErrors`
está activo, y CS1591 salta ante cualquier miembro público sin `///`.

- [ ] **Paso 8: Comprobar que el dominio sigue sin saber que EF Core existe**

```bash
grep -rn "EntityFrameworkCore" Backend/src/Tfg.Domain --include=*.cs
```

Esperado: sin resultados. Si aparece algo, EC-40.1 está roto y hay que arreglarlo antes de seguir.

- [ ] **Paso 9: Commit**

```bash
git add Backend/src/Tfg.Domain/Sessions Backend/src/Tfg.Infrastructure/Persistence
git commit -m "Entidades y configuración de sessions y refresh_tokens (RN-20.3, RN-20.4)"
```

---

## Tarea 5: Generar, revisar y aplicar la migración `AddSessions`

**Ficheros:**
- Crear (generado, no escrito a mano):
  `Backend/src/Tfg.Infrastructure/Persistence/Migrations/<timestamp>_AddSessions.cs`
- Modificar (generado): `Backend/src/Tfg.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs`

**Interfaces:**
- Consume: las entidades y configuraciones de la tarea 4.
- Produce: las tablas `sessions` y `refresh_tokens` en la base de datos `tfg`, sobre las que corre
  la tarea 6.

- [ ] **Paso 1: Generar la migración**

`-o Persistence/Migrations` es obligatorio: sin él, `dotnet ef` genera en `Migrations/` y el build
falla, porque `.editorconfig` exime de IDE0005 e IDE0161 solo a esa ruta. `-p` es donde viven las
migraciones y `-s` es de donde se leen los user-secrets con la cadena de conexión; ambos son
obligatorios.

```bash
dotnet tool restore
dotnet ef migrations add AddSessions -o Persistence/Migrations \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

- [ ] **Paso 2: Leer el SQL antes de aplicarlo**

```bash
dotnet ef migrations script --idempotent \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

Este es el paso que sustituye a «ver el test pasar»: no basta con que el comando termine. Buscar en
la salida y confirmar los siete puntos, uno a uno:

1. `CREATE TABLE sessions` con `session_id serial NOT NULL`, PK `pk_sessions`.
2. `user_id integer NOT NULL` con `CONSTRAINT fk_sessions_users_user_id ... ON DELETE CASCADE`.
3. `created_at`, `absolute_expires_at` como `timestamp with time zone NOT NULL`; `revoked_at`
   `timestamp with time zone NULL`; `revoked_reason smallint NULL`.
4. `CREATE INDEX ix_sessions_user_id ON sessions (user_id);`
5. `CREATE TABLE refresh_tokens` con `token_hash character varying(64) NOT NULL`.
6. `CONSTRAINT fk_refresh_tokens_sessions_session_id ... ON DELETE CASCADE`.
7. `CREATE UNIQUE INDEX ix_refresh_tokens_token_hash ON refresh_tokens (token_hash);`

**Si algo no cuadra**, la migración se corrige en la configuración y se regenera, no se edita a
mano:

```bash
dotnet ef migrations remove -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

`migrations remove` solo funciona mientras la migración no esté aplicada, así que este es el
momento de arreglarla.

- [ ] **Paso 3: Aplicar la migración**

```bash
dotnet ef database update -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

- [ ] **Paso 4: Comprobar el esquema aplicado con `psql`**

```bash
psql -h localhost -U tfg_app -d tfg -w -c "\d sessions"
psql -h localhost -U tfg_app -d tfg -w -c "\d refresh_tokens"
```

Esperado en `sessions`: seis columnas con los tipos del paso 2, el índice `ix_sessions_user_id` y
la clave ajena a `users` con `ON DELETE CASCADE`. Esperado en `refresh_tokens`: seis columnas,
`token_hash` como `character varying(64)`, `ix_refresh_tokens_token_hash` como **UNIQUE btree**, y
la clave ajena a `sessions` con `ON DELETE CASCADE`.

El `-w` hace que `psql` falle en el momento en vez de quedarse esperando una contraseña que nadie
va a teclear.

- [ ] **Paso 5: Commit**

```bash
git add Backend/src/Tfg.Infrastructure/Persistence/Migrations
git commit -m "Migración AddSessions: tablas sessions y refresh_tokens"
```

---

## Tarea 6: Verificar el esquema con las cinco consultas reales

**Por qué esta tarea es el cierre del plan:** un esquema que compila y migra puede seguir estando
mal. Lo que demuestra que estas dos tablas sostienen la funcionalidad es que el canje sea atómico,
que un token canjeado dos veces se detecte, que el `CASCADE` limpie las dos tablas y que la purga
se lleve exactamente lo que debe y nada más.

**Ficheros:**
- Crear: `Backend/scripts/verificacion-sesiones.sql`
- Modificar: `docs/registro-de-verificacion.md`
- Modificar: `docs/file_structure.md` (el árbol de `Backend/scripts/`)

**Interfaces:**
- Consume: las tablas creadas en la tarea 5.
- Produce: la evidencia de que el esquema soporta RN-20.4, RN-20.5 y RN-70.4, registrada en
  `registro-de-verificacion.md`.

- [ ] **Paso 1: Escribir el script de verificación**

Todo va dentro de una transacción que termina en `ROLLBACK`, así que no deja rastro. Crear
`Backend/scripts/verificacion-sesiones.sql`:

```sql
-- Verificación del esquema de sesiones y tokens de refresco.
-- Ejecuta las cinco queries no-CRUD del diseño contra datos de prueba.
-- No deja rastro en la base de datos: termina en ROLLBACK.
--
-- OJO: el bloque del índice UNIQUE espera un error. Ejecutar SIN ON_ERROR_STOP.

BEGIN;

-- Un usuario con tres familias: portátil, móvil y tablet.
CREATE TEMP TABLE fixture AS
WITH u AS (
    INSERT INTO users (email, username, password_hash, is_verified)
    VALUES ('sesiones@example.com', 'verificacion_sesiones',
            '$argon2id$v=19$m=19456,t=2,p=1$c2FsdGVkc2FsdGVk$aGFzaGVkaGFzaGVk', TRUE)
    RETURNING user_id
), portatil AS (
    INSERT INTO sessions (user_id, created_at, absolute_expires_at)
    SELECT user_id, now(), now() + INTERVAL '30 days' FROM u
    RETURNING session_id
), movil AS (
    INSERT INTO sessions (user_id, created_at, absolute_expires_at)
    SELECT user_id, now(), now() + INTERVAL '30 days' FROM u
    RETURNING session_id
), tablet AS (
    INSERT INTO sessions (user_id, created_at, absolute_expires_at)
    SELECT user_id, now(), now() + INTERVAL '30 days' FROM u
    RETURNING session_id
)
SELECT (SELECT user_id FROM u)         AS user_id,
       (SELECT session_id FROM portatil) AS portatil,
       (SELECT session_id FROM movil)    AS movil,
       (SELECT session_id FROM tablet)   AS tablet;

-- El primer token del portátil. El LEAST es el recorte de RN-20.3: 7 días, pero nunca
-- más allá del tope absoluto de la familia.
INSERT INTO refresh_tokens (session_id, token_hash, created_at, expires_at)
SELECT f.portatil,
       encode(sha256('secreto-portatil-1'::bytea), 'hex'),
       now(),
       LEAST(now() + INTERVAL '7 days', s.absolute_expires_at)
FROM fixture f JOIN sessions s ON s.session_id = f.portatil;

\echo '== 1. Longitud del hash: se espera 64 =='
SELECT length(token_hash) AS longitud FROM refresh_tokens;

\echo '== 2. Query 1, canjear: se espera una fila con es_valido = t =='
SELECT s.user_id, s.session_id, rt.token_id,
       (rt.used_at IS NULL
        AND rt.expires_at > now()
        AND s.revoked_at IS NULL
        AND s.absolute_expires_at > now()) AS es_valido
FROM refresh_tokens rt
JOIN sessions s ON s.session_id = rt.session_id
WHERE rt.token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex');

\echo '== 3. Query 2, marcar canjeado: se espera UPDATE 1 =='
UPDATE refresh_tokens SET used_at = now()
WHERE token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex')
  AND used_at IS NULL;

\echo '== 4. El mismo canje otra vez: se espera UPDATE 0 (dos pestañas a la vez) =='
UPDATE refresh_tokens SET used_at = now()
WHERE token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex')
  AND used_at IS NULL;

\echo '== 5. Detección de reuso: se espera es_reuso = t =='
SELECT rt.token_id, (rt.used_at IS NOT NULL) AS es_reuso
FROM refresh_tokens rt
WHERE rt.token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex');

\echo '== 6. Índice UNIQUE: se espera ERROR duplicate key =='
SAVEPOINT antes_del_duplicado;
INSERT INTO refresh_tokens (session_id, token_hash, created_at, expires_at)
SELECT portatil, encode(sha256('secreto-portatil-1'::bytea), 'hex'),
       now(), now() + INTERVAL '7 days'
FROM fixture;
ROLLBACK TO SAVEPOINT antes_del_duplicado;

\echo '== 7. Query 3, revocar la familia por reuso: se espera UPDATE 1 =='
UPDATE sessions SET revoked_at = now(), revoked_reason = 1
WHERE session_id = (SELECT portatil FROM fixture) AND revoked_at IS NULL;

\echo '== 8. La familia revocada ya no admite canje: se espera es_valido = f =='
SELECT rt.token_id,
       (rt.used_at IS NULL
        AND rt.expires_at > now()
        AND s.revoked_at IS NULL
        AND s.absolute_expires_at > now()) AS es_valido
FROM refresh_tokens rt
JOIN sessions s ON s.session_id = rt.session_id
WHERE rt.token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex');

\echo '== 9. Query 4, cambio de contraseña desde el movil: se espera UPDATE 1 =='
-- Solo la tablet cambia: el portátil ya estaba revocado por reuso y la condición
-- revoked_at IS NULL impide que el motivo 2 pise al motivo 1.
UPDATE sessions SET revoked_at = now(), revoked_reason = 2
WHERE user_id = (SELECT user_id FROM fixture)
  AND session_id <> (SELECT movil FROM fixture)
  AND revoked_at IS NULL;

\echo '== 10. Alcance de cada motivo: portatil=1, tablet=2, movil=NULL =='
SELECT CASE s.session_id
           WHEN f.portatil THEN 'portatil'
           WHEN f.movil    THEN 'movil'
           ELSE 'tablet'
       END AS dispositivo,
       s.revoked_reason
FROM sessions s CROSS JOIN fixture f
WHERE s.user_id = f.user_id
ORDER BY s.session_id;

-- Dos familias que la purga sí debe llevarse: una caducada y una revocada hace 8 días.
INSERT INTO sessions (user_id, created_at, absolute_expires_at)
SELECT user_id, now() - INTERVAL '31 days', now() - INTERVAL '1 day' FROM fixture;

INSERT INTO sessions (user_id, created_at, absolute_expires_at, revoked_at, revoked_reason)
SELECT user_id, now() - INTERVAL '10 days', now() + INTERVAL '20 days',
       now() - INTERVAL '8 days', 0
FROM fixture;

\echo '== 11. Query 5, purga: se espera DELETE 2 =='
DELETE FROM sessions
WHERE absolute_expires_at < now() OR revoked_at < now() - INTERVAL '7 days';

\echo '== 12. Quedan las tres familias recientes: se espera 3 =='
SELECT count(*) AS familias FROM sessions WHERE user_id = (SELECT user_id FROM fixture);

\echo '== 13. CASCADE al borrar la cuenta: se esperan 0 sesiones y 0 tokens =='
DELETE FROM users WHERE user_id = (SELECT user_id FROM fixture);
SELECT (SELECT count(*) FROM sessions WHERE user_id = (SELECT user_id FROM fixture)) AS sesiones,
       (SELECT count(*) FROM refresh_tokens) AS tokens;

ROLLBACK;
```

- [ ] **Paso 2: Ejecutarlo**

```bash
psql -h localhost -U tfg_app -d tfg -w -f Backend/scripts/verificacion-sesiones.sql
```

Esperado, bloque a bloque:

| Bloque | Resultado esperado | Qué demuestra |
|---|---|---|
| 1 | `64` | El hash cabe exacto en `varchar(64)` (RN-SEG-02) |
| 2 | 1 fila, `es_valido = t` | Query 1: el canje encuentra su fila por el índice |
| 3 | `UPDATE 1` | Query 2: el primer canje gana |
| 4 | `UPDATE 0` | **El canje es atómico**: dos pestañas no divergen |
| 5 | `es_reuso = t` | El token canjeado se marca, no se borra (RN-20.4) |
| 6 | `ERROR: duplicate key ... ix_refresh_tokens_token_hash` | El índice UNIQUE es real |
| 7 | `UPDATE 1` | Query 3: revocación de la familia por reuso |
| 8 | `es_valido = f` | Revocar la familia invalida sus tokens sin tocarlos |
| 9 | `UPDATE 1` | Query 4: solo la tablet, no la sesión actual (RN-20.5) |
| 10 | `portatil=1`, `tablet=2`, `movil=NULL` | Cada motivo con su alcance, y sin pisarse |
| 11 | `DELETE 2` | Query 5: la purga se lleva la caducada y la revocada hace 8 días |
| 12 | `3` | Y **no se lleva** las tres recientes (RN-70.4) |
| 13 | `sesiones = 0`, `tokens = 0` | El `CASCADE` de RN-70.2 limpia las dos tablas |

Si alguna fila no coincide, el esquema está mal: **no seguir a la etapa 2 hasta que coincidan.**

- [ ] **Paso 3: Comprobar que el `ROLLBACK` no dejó rastro**

```bash
psql -h localhost -U tfg_app -d tfg -w -c \
  "SELECT (SELECT count(*) FROM sessions) AS s, (SELECT count(*) FROM refresh_tokens) AS t;"
```

Esperado: `0` y `0`.

- [ ] **Paso 4: Registrar la verificación**

Dos ficheros. En `docs/file_structure.md`, en el árbol de `Backend/scripts/`, junto a
`verificacion-esquema.sql`:

```text
    └── verificacion-sesiones.sql   # Comprueba el canje, la rotación, la revocación y la purga
```

Y en `docs/registro-de-verificacion.md`, una sección nueva al final, siguiendo el formato de la que
ya existe:

```markdown
## Registro: plan «Modelado de datos de sesiones y tokens de refresco»

Etapa 1 de dos: documentos normativos y esquema. Sin tests automáticos, por el mismo motivo que el
plan del catálogo —EC-60.1 no obliga a ninguno aquí, y EC-60.2 prohíbe los de la configuración
fluida de EF Core—. Las reglas RN-20.3, RN-20.4, RN-20.5 y RN-SEG-02 se escriben en esta etapa y
se implementan, con sus tests obligatorios, en la etapa 2.

| Tarea | Cómo se verificó | Resultado |
|---|---|---|
| 1, 2 y 3. Documentos | `grep` de anclas, reglas y enlaces a `/Documentacion/` | (rellenar al ejecutar) |
| 4. Entidades y configuración | Compilación, y `grep` de EF Core en `Domain` | (rellenar al ejecutar) |
| 5. Migración | El SQL punto por punto, y `\d` de las dos tablas | (rellenar al ejecutar) |
| 6. Verificación del esquema | Los trece bloques del script | (rellenar al ejecutar) |

### El script de verificación de sesiones

`Backend/scripts/verificacion-sesiones.sql` crea un usuario con tres familias de sesión, ejecuta
las cinco *queries* no-CRUD del diseño y termina en `ROLLBACK`, así que no deja rastro. Los dos
bloques que más valen son el 4 y el 10: el 4 demuestra que el `AND used_at IS NULL` hace atómico el
canje, que es lo que impide que dos pestañas del mismo navegador emitan cadenas divergentes; el 10
demuestra que cada motivo de revocación tiene el alcance que le toca y que un motivo posterior no
pisa al anterior.
```

Las celdas «(rellenar al ejecutar)» se sustituyen por el resultado real **al terminar cada tarea**,
no al escribir el documento: ese registro existe para decir qué se ejecutó de verdad.

- [ ] **Paso 5: Commit**

```bash
git add Backend/scripts/verificacion-sesiones.sql docs/registro-de-verificacion.md \
  docs/file_structure.md
git commit -m "Verificación del esquema de sesiones: canje atómico, reuso, revocación y purga"
```

---

## Qué queda demostrado al terminar la etapa 1

- Los tres documentos normativos describen la sesión igual que el código, y la trazabilidad
  `CU` ↔ `RN` cierra en los dos sentidos.
- La contradicción de RN-SEG-01 está resuelta: la prohibición de SHA-256 queda acotada a
  contraseñas de usuario, con el motivo escrito.
- Las tablas `sessions` y `refresh_tokens` existen en PostgreSQL con sus tipos, sus dos `CASCADE`,
  el índice de `user_id` y el índice UNIQUE de `token_hash`.
- **El canje es atómico**: dos peticiones simultáneas no pueden emitir dos cadenas divergentes.
- **El reuso se detecta**: un token canjeado se marca y sigue ahí para delatar el segundo intento.
- **Cada motivo de revocación tiene el alcance correcto**, y uno posterior no pisa al anterior.
- La purga se lleva lo caducado y lo revocado hace más de una semana, y nada más.
- Borrar la cuenta limpia las dos tablas en cascada, como exige RN-70.2.

Nada de esto depende de que exista todavía ni un manejador ni un controlador. Ese es el objetivo:
si el esquema estuviera mal diseñado, se descubre aquí y no después de haber construido encima.

## La etapa 2

Se escribe **cuando toque ejecutarla**, y no ahora, porque depende de decisiones que no están
tomadas. Su contenido:

| Bloque | Qué lleva |
|---|---|
| Puerto de tokens | Generación del secreto y hash SHA-256, en `Application` con implementación en `Infrastructure/Identity/`, al lado de `Argon2PasswordHasher`. Test obligatorio de RN-SEG-02 |
| Emisión de JWT | `ITokenService`, la firma con `Jwt:Secret` y el `TODO` de JWT que hoy está comentado en `Program.cs` |
| Manejadores | `LoginUser` (CU-02), el refresco (RN-20.4), `Logout` (CU-03) y la revocación de RN-20.5 en `ChangePassword` (CU-04). Los dos `DbSet` suben aquí a `IAppDbContext` |
| Controlador | `AuthController` con los *endpoints* de login, refresco y cierre de sesión, y los errores en el formato de EC-50.1 |
| Purga | RN-70.4 dentro del `BackgroundService` |
| Cliente | El *single-flight* de refresco en la capa de TanStack Query |

**Tres cosas hay que decidir antes de poder escribir ese plan.** Las tres son tuyas, no mías:
EC-80.2 me prohíbe inventarme reglas de negocio que falten.

1. **El transporte del token de refresco: cookie `HttpOnly` o cuerpo de la respuesta.** La
   especificación de diseño lo deja fuera de alcance a propósito. No afecta al esquema —por eso la
   etapa 1 puede ejecutarse ya— pero decide la forma de los *endpoints*, y tiene implicaciones
   opuestas: la cookie protege frente a XSS y obliga a defenderse de CSRF; el cuerpo hace lo
   contrario. Es la primera pregunta de esa sesión de diseño.
2. **Dónde viven los tests de `Infrastructure`.** Hoy ningún proyecto de test referencia a
   `Tfg.Infrastructure`, así que el test obligatorio de RN-SEG-02 no tiene dónde ir. **Y esto ya es
   deuda, no un problema nuevo**: EC-60.1 exige test del parseo de la cadena PHC,
   `Argon2PasswordHasher` vive en `Infrastructure` y ese test tampoco existe. Las salidas son un
   cuarto proyecto de test o probar a través de `Tfg.Api.IntegrationTests`; `file_structure.md`
   fija hoy tres proyectos, así que cambiarlo es decisión tuya.
3. **El orden respecto a los planes del catálogo.** La purga de RN-70.4 vive dentro del
   `BackgroundService` del escaneo de precios, que no existe: llega en el plan 3 de aquella serie.
   O la etapa 2 espera a ese plan, o crea el `BackgroundService` por su cuenta —lo que duplicaría
   una decisión de arquitectura—, o la purga se aplaza y se ejecuta a mano mientras tanto. Mi
   recomendación es aplazar solo la purga: es lo único de la etapa 2 que depende de ese plan, y una
   tabla de sesiones sin purgar durante unas semanas no rompe nada.

## Lo que falta para tener modelado todo el proyecto

Con esta etapa quedan modeladas doce tablas: las once del plan del catálogo más las dos de la
sesión, sobre `users`. Para cerrar el modelado de datos del proyecto entero faltan las de los
planos: los propios planos, los guardados de [Tu Biblioteca], los vínculos plano-POI y los upvotes.

**Ese bloque no se puede planificar todavía, y el motivo es concreto:** en
`arquitectura-de-datos.md` esas cuatro tablas ni siquiera tienen nombre decidido —están escritas
como «tabla [layouts], [plans] o nombre similar...»— y arrastran decisiones abiertas de verdad: qué
identifica a un POI cuando no está en Google Maps, cómo se relaciona un plano importado con su
original, y dónde vive el `is_active` del patrón «ID First». Escribirlas directamente en un plan
sería inventarme el diseño. Necesitan su propia sesión de *brainstorming* antes, igual que la tuvo
la sesión JWT.

Si el objetivo es tener la base de datos entera antes de empezar con las funcionalidades, el orden
que recomiendo es: ejecutar esta etapa 1, diseñar el bloque de planos, ejecutar su etapa de
modelado, y solo entonces abrir las etapas 2 de ambos.
