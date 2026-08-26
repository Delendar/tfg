# Especificación: andamiaje transversal (F0)

Fecha: 2026-08-26
Estado: **diseñado, sin implementar**. Cubre la épica 0 completa del backlog: las ocho tarjetas
`DEC-01`, `DEC-02` e `INF-01` … `INF-06`.

## Objetivo

Dejar el backend en condiciones de recibir el primer caso de uso. Nada de lo que hay aquí produce
una pantalla ni un endpoint de negocio; todo ello, si llegara después, obligaría a reabrir código ya
escrito. Son cuatro cosas: el contrato de error de la API, la cadena de autenticación, el emisor de
tokens y el arnés de pruebas de integración — más dos decisiones que fijan contratos públicos.

### El problema del punto de partida

De las ocho tarjetas de la épica 0 no hay ninguna hecha. Tres hechos del repositorio de hoy fijan el
alcance:

1. **`UseAuthorization()` está en el pipeline y `UseAuthentication()` no.** Hoy es inocuo porque no
   existe ningún controlador. En cuanto exista el primero con `[Authorize]`, devolverá `401`
   **siempre**, con token válido y todo, y sin ningún mensaje que oriente. Es el fallo silencioso
   más caro que hay ahora mismo en el repositorio.
2. **`UseExceptionHandler()` no tiene a quién llamar.** No hay ningún `IExceptionHandler`
   registrado, de modo que `EC-50.1` no se cumple en ninguna respuesta.
3. **`IAppDbContext` expone un solo `DbSet`.** Es coherente —`Tfg.Application` solo declara lo que
   consume, y hoy no consume nada—, pero significa que el primer manejador que toque sesiones no
   compilará hasta ampliarla.

## Decisiones tomadas

### D-1 · La sesión actual se identifica por el claim `sid` del JWT (DEC-01)

`CU-03` revoca la familia desde la que se pide y `CU-04` revoca todas menos la actual. Ambos
necesitan que el servidor sepa cuál es «la actual», y hoy no hay nada especificado que se lo diga.

Se elige que el JWT de acceso lleve un claim `sid` con el `session_id`, frente a la alternativa de
que el cliente envíe el secreto del token de refresco en esas dos operaciones.

**Por qué:** la alternativa obligaría a que el cierre de sesión y el cambio de contraseña
manipulasen el token de refresco, y `EC-40.7` lo confina a `lib/api-client.ts`. Sacarlo de ahí
esparce el ciclo de vida del token por toda la capa de características.

**Lo que cuesta:** el `sid` viaja en el cuerpo del JWT, que es Base64Url y por tanto legible por el
cliente. Se asume porque es un entero autoincremental opaco: no permite deducir el usuario, ni el
número de sesiones ajenas, ni sirve como credencial — cualquier operación que lo use exige además
un JWT con firma válida. Obliga a enmendar `RN-SEG-02` §3.2, que hoy prohíbe sin matices devolver
el `session_id` al cliente.

**Alternativa descartada:** añadir a `sessions` una columna `public_id` de tipo `uuid` y poner esa
en el claim, dejando `RN-SEG-02` intacta. Cuesta una columna, un índice y una migración para
proteger un valor que ya es opaco.

### D-2 · Los segmentos de URL van en inglés, en `kebab-case` y en plural (DEC-02)

`EC-10.3` cubre tipos, métodos, variables, tablas y ficheros, pero no rutas HTTP.

**Por qué:** una URL es un identificador público y permanente. `/api/shopping-lists` se lee igual que
la tabla `shopping_lists` y que el `ShoppingListsController` que la sirve; `/api/listas-de-la-compra`
obligaría a traducir en cada frontera y a decidir qué hacer con tildes y eñes.

Cambiarlo más tarde es cambiar tantos contratos públicos como controladores haya escritos.

### D-3 · Los incumplimientos de una RN se lanzan como `DomainException` (INF-02)

Hay una tensión real entre dos reglas ya escritas: `EC-50.1` exige que el código de la regla
(`ERROR_LOGIN_FAILED`) llegue al `ProblemDetails` de la respuesta, y `EC-50.5` dice que los fallos
esperados se devuelven, no se lanzan.

Se resuelve a favor de las excepciones, y se acota `EC-50.5` a su ámbito real (enmienda E-4).

**Por qué:**

- El código de error **no lo inspecciona nadie por el camino**: viaja intacto desde el manejador
  hasta la frontera HTTP. Devolverlo obligaría a que cada manejador y cada controlador lo
  propagasen a mano.
- **Los modos de fallo por descuido no son equivalentes.** Olvidar comprobar un resultado devuelve
  un `200` con un cuerpo vacío, en silencio; olvidar capturar una excepción devuelve un `500`
  registrado en el log.
- **El argumento de coste de `EC-50.5` no aplica aquí.** Una excepción en .NET cuesta entre 10 y
  50 µs. Un login fallido ya paga ~50 ms de Argon2id por `RN-SEG-01`: la excepción es el 0,1 % de
  la petición.
- Un `Result<T>` genérico con `Nullable` en modo estricto y `TreatWarningsAsErrors` exige
  `default!` o anotaciones `[MemberNotNullWhen]`. Son 60-80 líneas de tipo genérico frente a ocho.

**Alternativa descartada:** `Result` / `Result<T>` en `Tfg.Domain/Common`, con un método de
extensión en `Tfg.Api` que lo convierta en `ProblemDetails`. Es lo que la letra de `EC-50.5` pide
hoy, pero paga la ceremonia `result.IsFailure ? … : …` en cada endpoint y sitúa la tabla
`código → status` en un fichero distinto del punto donde se decide el fallo.

### D-4 · Los tests de integración de F0 corren sin base de datos (INF-05)

`docs/file_structure.md` anota «WebApplicationFactory sobre PostgreSQL», pero la decisión no está
tomada ni implementada.

Se pospone a F1. La factoría de pruebas fuerza el entorno a `Testing` —lo que deja fuera el
`CatalogSeeder`, que solo corre en `Development`— e inyecta una cadena de conexión sintética.
**EF Core no abre conexión hasta la primera consulta**, y ninguna de las pruebas de F0 hace ninguna.

**Por qué:** coste cero, sin dependencias nuevas, y las tres pruebas de cierre de F0 quedan verdes
de verdad. La primera tarjeta que necesita escribir filas es `CU-01`, en F1, y es ahí donde la
decisión —PostgreSQL de test o Testcontainers— tiene información suficiente para tomarse.

**Alternativas descartadas:** una base `tfg_test` en el PostgreSQL local (ata las pruebas a la
máquina y exige escribir la limpieza entre tests a mano) y `Testcontainers.PostgreSql` (dependencia
nueva que requiere aprobación por `EC-80.3`, y Docker instalado y arrancado para compilar un test).

### D-5 · F0 prueba la cadena de autenticación en los dos sentidos

El criterio de terminación de F0 exige llamar a un endpoint autenticado, y hoy no existe ningún
controlador. Se añade un `DiagnosticsController` con `GET /api/diagnostics/whoami` marcado
`[Authorize]`, y `INF-04` (emisión de tokens) se implementa dentro de F0, no se pospone a `CU-02`.

**Por qué:** un `401` sale idéntico si la cadena está bien configurada y si está rota. Sólo el
camino positivo —token emitido por el propio sistema, aceptado por el validador— distingue ambos
casos, y los errores que se esconden ahí (`ValidIssuer` que no casa, `ClockSkew` por defecto,
`MapInboundClaims` reescribiendo los nombres de los claims) son exactamente los que F0 existe para
prevenir. Además `INF-04` no es código especulativo: `RN-20.3` y `RN-SEG-02` lo especifican hasta
el byte.

## Enmiendas a los documentos

Van en el primer commit, antes que ningún `.cs`, por `EC-70.3`.

### E-1 · `RN-20.5` — condición nueva

Se añade una quinta condición de validación:

> **5.** El servidor identifica «la sesión actual» por el claim `sid` del JWT de acceso, que
> contiene el `session_id` de la familia desde la que se emitió. Los motivos `Logout` (0) y
> `PasswordChanged` (2) resuelven su alcance a partir de ese claim, sin que el cliente tenga que
> enviar el secreto del token de refresco.

Y a «Acciones del sistema», la justificación de D-1 con su límite asumido. La trazabilidad ya cita
`CU-03` y `CU-04`; no cambia.

### E-2 · `RN-SEG-02` §3.2 — la prohibición se acota

Hoy: *«Queda prohibido devolver al cliente el `token_id` o el `session_id`: lo único que sale del
servidor es el secreto opaco.»*

Pasa a:

> Queda prohibido devolver al cliente el `token_id`. El `session_id` viaja **únicamente** como claim
> `sid` del JWT de acceso, según la condición 5 de RN-20.5; no aparece en ningún cuerpo de respuesta
> ni en ninguna URL. Lo único que sale del servidor por el canal del refresco sigue siendo el
> secreto opaco.

### E-3 · `EC-10.3` — el idioma de las rutas

El enunciado pasa a enumerar «tipos, métodos, variables, tablas, ficheros **y segmentos de URL**», y
el «Por qué» añade la justificación de D-2, junto con la forma: `kebab-case` y plural para las
colecciones.

### E-4 · `EC-50.5` — se acota a las primitivas

Enunciado nuevo: **«Los fallos esperados de una primitiva se devuelven; los incumplimientos de una
RN se lanzan»**.

> Las primitivas de `Domain` e `Infrastructure` que pueden fallar de forma normal —parseo,
> verificación, conversión— exponen un patrón `TryParse` o un resultado. Referencia existente:
> `Argon2PasswordHasher.TryParse`.
>
> El incumplimiento de una `RN-NN` detectado en un manejador de `Application` se lanza como
> `DomainException` con el código de la regla, y lo traduce el manejador de excepciones de
> `EC-50.1`.

El «Por qué» recoge los cuatro argumentos de D-3.

### E-5 · `EC-40.8` — regla nueva

> **La hora se obtiene de `TimeProvider`, nunca de `DateTime.UtcNow`**
>
> Todo código de `Application` e `Infrastructure` que necesite el instante actual recibe
> `TimeProvider` por constructor y llama a `GetUtcNow()`.
>
> **Por qué:** `DateTime.UtcNow` es una dependencia oculta del reloj del sistema. Con ella, probar
> que una sesión caduca a los 30 días exige esperar 30 días. Lo necesitan RN-20.3, RN-20.4, RN-30.3
> y RN-70.4.
>
> **Verificación:** manual.

Va en la decena `EC-40 Arquitectura y límites` porque es una regla sobre de qué puede depender cada
capa, igual que `EC-40.1` y `EC-40.5`.

### E-6 · `EC-60.4` — los nombres de test van en inglés

El ejemplo actual, `Hash_ProduceSaltDistintoPorContraseña_RN_SEG_01`, contradice `EC-10.3`: un
nombre de método de test es un identificador. Se corrige:

> El nombre va **en inglés**, como todo identificador (`EC-10.3`), con la forma
> `Método_Escenario_ResultadoEsperado_RN_NN`.
>
> ```csharp
> // ✓
> [Fact]
> public void Hash_ProducesDistinctSaltPerPassword_RN_SEG_01() { … }
> ```

Los comentarios `///` y el cuerpo del test siguen en español. Llega en el momento barato: los tres
proyectos de pruebas están vacíos.

### E-7 · `EC-50.1` — los tres códigos que no vienen de ninguna RN

Este diseño introduce `ERROR_UNAUTHENTICATED`, `ERROR_FORBIDDEN` y `ERROR_INTERNAL`, que **no
aparecen en `logica-de-negocio.md`** porque no son incumplimientos de una regla de negocio: son
fallos de la capa de transporte. Dejarlos sin documentar sería inventar vocabulario por la puerta de
atrás, justo lo que `EC-80.2` prohíbe. Se añaden a `EC-50.1`:

> El código del cuerpo viaja en la extensión de primer nivel `code`, nunca en `type` ni en `title`.
> Procede de la `RN-NN` incumplida. Los tres códigos de transporte, que no pertenecen a ninguna
> regla de negocio, son: `ERROR_UNAUTHENTICATED` (401, falta el token o no es válido),
> `ERROR_FORBIDDEN` (403, identificado pero el recurso no le pertenece) y `ERROR_INTERNAL` (500,
> fallo imprevisto; el cuerpo nunca incluye la traza ni el mensaje de la excepción).

### E-8 · `docs/file_structure.md` — dos correcciones

- `Tfg.Api.IntegrationTests/ # WebApplicationFactory sobre PostgreSQL` pasa a
  `# WebApplicationFactory; la BBDD de test se decide en F1 (ver INF-05)`, por D-4.
- `Middleware/ # ExceptionHandlingMiddleware -> ProblemDetails` pasa a
  `# AppExceptionHandler -> ProblemDetails`. El nombre actual es anterior a `IExceptionHandler`,
  que no es un middleware.

## Diseño del código

### 1 · El contrato de error (INF-02)

**`Tfg.Domain/Common/DomainErrorKind.cs`** — un enum cerrado de cinco valores: `Validation`,
`Unauthenticated`, `Forbidden`, `NotFound`, `Conflict`.

**`Tfg.Domain/Common/DomainException.cs`** — sellada, con `Kind` y `Code`:

```csharp
public sealed class DomainException(DomainErrorKind kind, string code) : Exception(code)
{
    public DomainErrorKind Kind { get; } = kind;
    public string Code { get; } = code;
}
```

`Tfg.Domain` no puede referenciar ASP.NET Core (`EC-40.1`), así que la excepción **no lleva el
status HTTP**: lleva la naturaleza del fallo en vocabulario de dominio, y la frontera la traduce.
La consecuencia importante es que **la tabla de traducción tiene cinco entradas y no crece nunca**:
está acotada por el enum, no por el número de reglas. Añadir `ERROR_UPVOTE_ALREADY_EXISTS` en F5 no
toca `Tfg.Api`.

Los cinco valores cubren todo lo escrito hoy en `logica-de-negocio.md`: `ERROR_EMAIL_VOID` y
`ERROR_PASSWORD_VOID` son `Validation`; `ERROR_LOGIN_FAILED` y `ERROR_REFRESH_FAILED` son
`Unauthenticated`; los duplicados de `RN-10.1` y `RN-10.2` son `Conflict`.

**`Tfg.Api/Middleware/AppExceptionHandler.cs`** — `IExceptionHandler` sellado, registrado con
`AddExceptionHandler<AppExceptionHandler>()`. El `app.UseExceptionHandler()` que ya está en
`Program.cs` lo activa sin más cambios. Hace tres cosas:

1. `DomainException` → traduce `Kind` a status con un `switch` de cinco brazos y escribe el
   `ProblemDetails` por `IProblemDetailsService`, con el código en la extensión `code`.
2. Cualquier otra excepción → `500` con `code: "ERROR_INTERNAL"`, **sin `detail`, sin traza y sin el
   mensaje de la excepción**.
3. Registra siempre, nunca traga (`EC-50.2`), pero en niveles distintos: `DomainException` a
   `Information`, lo imprevisto a `Error`. Sin esa distinción cada login fallido —tráfico normal—
   ensucia el log de errores.

**La forma de la respuesta:**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "code": "ERROR_LOGIN_FAILED",
  "traceId": "00-8f3a...-01"
}
```

El código va en una extensión de primer nivel llamada `code`, no en `type` ni en `title`: `type`
debe ser un URI según RFC 7807, y `title` es texto legible que `EC-50.1` prohíbe expresamente que el
frontend interprete.

### 2 · La cadena de autenticación (INF-03)

**`Tfg.Infrastructure/Identity/JwtOptions.cs`** — enlazado en `AddInfrastructure` con
`.ValidateDataAnnotations().ValidateOnStart()`:

| Propiedad | Anotación | Origen |
|---|---|---|
| `Secret` | `[Required, MinLength(32)]` | user-secrets / variable de entorno |
| `Issuer`, `Audience` | `[Required]` | `appsettings.json` |
| `AccessTokenMinutes` | `[Range(1, 60)]`, por omisión 15 | RN-20.3 cond. 1 |
| `RefreshTokenDays` | `[Range(1, 30)]`, por omisión 7 | RN-20.3 cond. 3 |
| `SessionDays` | `[Range(1, 365)]`, por omisión 30 | RN-20.3 cond. 2 |

`MinLength(32)` no es adorno: HMAC-SHA256 exige una clave de 256 bits, y con una más corta
`SymmetricSecurityKey` falla en la primera petición con un mensaje que no menciona la configuración.
`SessionDays` es nuevo — el tope absoluto de 30 días de `RN-20.3` no está hoy en `appsettings.json`
y `INF-04` lo necesita. Se queda bajo la sección `Jwt` pese a no ser una propiedad del JWT, para no
invalidar el user-secret ya establecido.

**`Program.cs`** — la cadena, con `JwtBearerOptions` configurado por el patrón de opciones para no
leer la configuración dos veces:

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) => { /* TokenValidationParameters */ });
```

Dos ajustes deliberados en `TokenValidationParameters`:

- **`ClockSkew = TimeSpan.Zero`.** El valor por omisión son cinco minutos: con él un token de 15
  minutos vale 20 y una prueba de caducidad falla sin explicación. La tolerancia existe para relojes
  desincronizados entre servidores; aquí emisor y validador son el mismo proceso.
- **`MapInboundClaims = false`.** Por omisión el manejador reescribe `sub` como
  `ClaimTypes.NameIdentifier`. Desactivado, el claim que se lee se llama igual que el que se
  escribió, y `sid` sobrevive intacto.

Y en el pipeline, la línea que hoy falta:

```csharp
app.UseAuthentication();   // ◄── NUEVA, y obligatoriamente antes
app.UseAuthorization();
```

**El `401` tiene cuerpo por decisión, no por casualidad.** `AddProblemDetails()` y
`UseStatusCodePages()` ya están en `Program.cs` y probablemente bastarían para que un `401` sin
token saliese con cuerpo, pero ese cuerpo sería genérico y **sin la extensión `code`**. Ese `code`
hace falta: `lib/api-client.ts` tiene que distinguir «token caducado, refresca» de «este `401` es
definitivo» para cumplir `EC-40.7`. Se implementan explícitamente `JwtBearerEvents.OnChallenge` →
`401` con `code: "ERROR_UNAUTHENTICATED"` y `OnForbidden` → `403` con `code: "ERROR_FORBIDDEN"`,
escritos por el mismo `IProblemDetailsService` que usa `AppExceptionHandler`. Así **todos los
errores de la API tienen una sola forma**, vengan de una excepción de dominio o del handler de
autenticación.

### 3 · `TimeProvider` (INF-06)

Una línea en `Program.cs`: `builder.Services.AddSingleton(TimeProvider.System);`. La convención que
lo acompaña es la regla nueva `EC-40.8` (enmienda E-5).

### 4 · La emisión de tokens (INF-04)

**`Tfg.Application/Common/Interfaces/ITokenService.cs`**:

```csharp
public interface ITokenService
{
    string CreateAccessToken(Session session);
    IssuedRefreshToken CreateRefreshToken();
    string HashRefreshToken(string secret);
}
```

**El puerto no escribe en la base de datos.** No crea la fila de `sessions` ni la de
`refresh_tokens`: eso es trabajo del manejador de `CU-02` a través de `IAppDbContext`.
`ITokenService` es una fábrica de criptografía, lo que lo deja probable sin base de datos y sin
dobles de prueba.

`CreateAccessToken` recibe la `Session` entera y no `(int userId, int sessionId)`: dos enteros
seguidos del mismo tipo son un error de intercambio que el compilador nunca vería.

**`Tfg.Application/Common/Models/IssuedRefreshToken.cs`** — `readonly record struct` con `Secret`
(43 caracteres, se devuelven al cliente una sola vez) y `Hash` (64 caracteres, se guardan). Que sean
dos campos de un mismo valor, y no dos llamadas separadas, hace imposible guardar el hash de un
secreto distinto del que se envió.

**`Tfg.Infrastructure/Identity/JwtTokenService.cs`** — recibe `IOptions<JwtOptions>` y
`TimeProvider` (`EC-40.8`). Emite con `JsonWebTokenHandler`, firmado HMAC-SHA256:

| Claim | Valor | Origen |
|---|---|---|
| `sub` | `session.UserId` | quién |
| `sid` | `session.SessionId` | **D-1** |
| `iss` / `aud` | de `JwtOptions` | deben casar con la validación del §2 |
| `iat` / `nbf` | `clock.GetUtcNow()` | |
| `exp` | `+ AccessTokenMinutes` | RN-20.3 cond. 1 |

No lleva `jti`: un identificador único de token solo sirve para una lista negra, y `RN-20.5` asume
expresamente la ventana de 15 minutos en vez de mantenerla (`EC-80.5`).

**El detalle que decide si el refresco funciona.** `RN-SEG-02` §2.1 dice «se guarda el SHA-256 del
secreto», y hay dos lecturas posibles: hashear los 32 bytes crudos del CSPRNG, o hashear la cadena
Base64Url de 43 caracteres. **Tiene que ser la segunda**: en el canje (`RN-20.4` cond. 1) el
servidor recibe una cadena, no bytes. Si la emisión hashea los bytes y la verificación hashea la
cadena, ningún refresco casa jamás, y el síntoma —`ERROR_REFRESH_FAILED` siempre, con datos
aparentemente correctos en la tabla— no apunta a la causa por ninguna parte. Queda escrito en el
`<remarks>` de la implementación y lo cubre una prueba.

Los tokens de refresco no necesitan ningún paquete: `RandomNumberGenerator.GetBytes(32)`,
`System.Buffers.Text.Base64Url` y `Convert.ToHexStringLower(SHA256.HashData(...))` son BCL de
.NET 9.

**Dependencia nueva, aprobada por el autor (`EC-80.3`):** `Microsoft.IdentityModel.JsonWebTokens` en
`Tfg.Infrastructure.csproj`. `Tfg.Api` ya tiene `Microsoft.AspNetCore.Authentication.JwtBearer`, que
**valida** tokens, pero quien los **firma** vive en `Tfg.Infrastructure`, que no ve ese paquete: las
referencias van `Api → Infrastructure`. No entra nada nuevo en el árbol de dependencias — el paquete
ya está en la solución de forma transitiva a través de `JwtBearer 9.0.18`; solo pasa a ser directo
en otro proyecto. La alternativa, construir el JWT a mano, no es defendible teniendo el paquete ya
en casa.

### 5 · `IAppDbContext` (INF-01)

Dos miembros, y solo dos: `DbSet<Session> Sessions` y `DbSet<RefreshToken> RefreshTokens`.
`AppDbContext` ya los expone con esos nombres exactos, de modo que **la implementación no se toca**.

No se añaden los dieciocho de golpe: esa interfaz es el inventario de lo que la lógica de negocio
toca de verdad, y rellenarla entera la convierte en ruido. Cada épica amplía la suya.

### 6 · El arnés de pruebas (INF-05)

**`Tfg.Api.IntegrationTests/ApiFactory.cs`** — `WebApplicationFactory<Program>` que hace dos cosas:

- `UseEnvironment("Testing")`, lo que deja fuera el bloque `IsDevelopment()` de `Program.cs` y por
  tanto el `CatalogSeeder`, que sí necesitaría base de datos.
- Inyecta una cadena de conexión sintética y un `Jwt:Secret` de prueba, para que `AddInfrastructure`
  no lance y `ValidateOnStart` pase.

**`Tfg.Api/Controllers/DiagnosticsController.cs`** — `[Authorize] GET /api/diagnostics/whoami`,
que devuelve el `sub` y el `sid` leídos de `HttpContext.User`. En inglés y `kebab-case`, según D-2.
No es andamio desechable: sigue siendo útil para diagnosticar un despliegue.

## Pruebas

Cuatro pruebas obligatorias por `EC-60.1` punto 3 (serialización de formatos externos). `EC-60.1`
manda el código de `Tfg.Infrastructure` a `Tfg.Api.IntegrationTests`, que es donde viven:

| Prueba | Qué protege |
|---|---|
| `CreateRefreshToken_ProducesA43CharBase64UrlSecret_RN_SEG_02` | 43 caracteres, sin `+`, `/` ni `=` |
| `CreateRefreshToken_ProducesA64CharLowercaseHexHash_RN_SEG_02` | `RN-SEG-02` §2.1 |
| `HashRefreshToken_MatchesTheHashOfTheIssuedSecret_RN_SEG_02` | **el fallo de bytes-contra-cadena** |
| `CreateRefreshToken_NeverRepeatsTheSecret_RN_SEG_02` | `RN-SEG-02` §1.3 |

Y tres pruebas de cierre de F0, pedidas explícitamente por el criterio de terminación del roadmap
(lo que satisface `EC-60.3`):

| Prueba | Qué demuestra |
|---|---|
| `WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1` | Que `UseAuthentication()` está en el pipeline y que `OnChallenge` produce cuerpo con `code` |
| `WhoAmI_WithValidToken_ReturnsTheTokenSid_RN_20_5` | Que emisión y validación casan: `iss`, `aud`, clave y `MapInboundClaims` |
| `WhoAmI_WithExpiredToken_Returns401_RN_20_3` | Que `ClockSkew` es cero y `exp` se respeta — se emite con un `TimeProvider` falso adelantado, sin dormir la prueba |

Las tres no son pruebas de humo de las que prohíbe `EC-60.2`: no comprueban que la aplicación
arranca, sino aserciones concretas sobre el contrato de error y sobre la correspondencia entre
emisor y validador. La segunda es la que justifica D-5.

## Orden de ejecución

Ocho commits, en el orden que imponen las dependencias del backlog:

```text
1. DEC-01 + DEC-02   Las ocho enmiendas E-1 … E-8. Ningún .cs.
2. INF-06            TimeProvider. Una línea; desbloquea INF-04.
3. INF-01            IAppDbContext: dos miembros.
4. INF-02            DomainErrorKind + DomainException + AppExceptionHandler.
5. INF-03            JwtOptions + AddJwtBearer + UseAuthentication + OnChallenge/OnForbidden.
6. INF-04            ITokenService + IssuedRefreshToken + JwtTokenService + las 4 pruebas [TEST].
7. INF-05            ApiFactory + DiagnosticsController + las 3 pruebas de cierre.
8. Verificación      docs/registro-de-verificacion.md con lo ejecutado y su salida.
```

El commit 1 va primero por `EC-70.3` y agrupa las ocho enmiendas porque son una sola decisión
repartida en tres ficheros (`logica-de-negocio.md`, `CODING_STANDARDS.md` y `file_structure.md`).
El 8 es el punto 4 de la definición de «Hecho» del backlog, el que el
propio documento avisa de que siempre se olvida.

## Criterio de terminación

F0 está hecha cuando:

1. `dotnet build tfgapp.sln` compila sin un solo aviso (con `TreatWarningsAsErrors`).
2. `dotnet test` da verde con las siete pruebas.
3. `WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1` recibe un `401` **con cuerpo
   `ProblemDetails` y extensión `code`**, no un `401` vacío.
4. La aplicación **no arranca** si falta `Jwt:Secret`, y el mensaje lo dice.
5. Lo ejecutado está anotado en `docs/registro-de-verificacion.md`.
6. La trazabilidad está al día: `RN-20.5` y `RN-SEG-02` citan sus `CU`, y los enlaces tocados que
   apuntaban a `/Documentacion/...` están corregidos.

## Fuera de alcance

- **Cualquier caso de uso.** No hay registro, ni login, ni endpoint de refresco: eso es F1.
  `ITokenService` se implementa, pero su primer consumidor de negocio llega en `CU-02`.
- **La decisión de base de datos de pruebas**, pospuesta a F1 por D-4.
- **El frontend.** F0 no tiene ninguna tarjeta de `tfgweb/`; `App.tsx` sigue siendo la demo de Vite
  hasta F2.
- **Escribir el `CU` del endpoint de refresco.** El roadmap lo señala como hueco de especificación
  de F1, no de F0.

## Riesgos conocidos

- **`app.UseHttpsRedirection()` en el servidor de pruebas.** Sin puerto HTTPS configurado no
  redirige —registra un aviso y sigue—, pero si diera problemas la salida es fijar `BaseAddress` a
  `https://localhost` al crear el cliente.
- **La versión de `Microsoft.IdentityModel.JsonWebTokens`** debe alinearse con la que arrastra
  `JwtBearer 9.0.18`, para no acabar con dos árboles de `Microsoft.IdentityModel` en la solución. Se
  fija al compilar, no antes.
- **`traceId` en el `ProblemDetails`.** Se espera que `AddProblemDetails()` lo añada por su cuenta;
  no está verificado en este repositorio y se confirma al ejecutar las pruebas (`EC-80.6`).
