# 05 — Estructura, clases necesarias y uso de `IAppDbContext`

> Deriva de `docs/file_structure.md`, que es la fuente de la estructura. Este documento la
> **rellena** con los nombres de clase concretos que exigen los CU-01..CU-17 y las funcionalidades
> descritas en `diseño-tfg.md`.
> Prerrequisitos: `02-inyeccion-y-pipeline.md` (ciclos de vida) y `04-sessions-vs-jwt.md` (RN-20).
>
> **Revisado tras INF-01, INF-02 e INF-03.** La primera versión de este documento daba por hecho que
> un manejador devolvía `Result<T>`; EC-50.5 se reescribió después y hoy dice lo contrario —los
> incumplimientos de una `RN-NN` se **lanzan** como `DomainException`—, y `AppExceptionHandler` ya
> está implementado. Todos los ejemplos están reescritos con ese contrato. Si encuentras `Result<T>`
> en algún apunte, es de la versión vieja.

Marcadores usados en todo el documento:

```text
  [HOY]      ya existe en el repositorio
  [CU-NN]    lo exige ese caso de uso
  [SIN CU]   funcionalidad descrita en diseño-tfg.md sin caso de uso escrito.
             NO implementar sin especificarla antes (EC-80.2, EC-70.3).
```

---

# Parte 1 — El árbol completo

```text
Backend/src/
│
├── Tfg.Domain/                      ← SIN dependencias. Ni EF Core, ni ASP.NET Core.
│   │                                  Si aparece un "using Microsoft.EntityFrameworkCore"
│   │                                  aquí, la arquitectura está rota (EC-40.1).
│   ├── Common/
│   │   ├── DomainException.cs       [HOY] incumplimiento de una RN: Kind + Code
│   │   ├── DomainErrorKind.cs       [HOY] Validation · Unauthenticated · Forbidden ·
│   │   │                                  NotFound · Conflict. Vocabulario de dominio,
│   │   │                                  NO de HTTP: la traducción a código de estado
│   │   │                                  la hace AppExceptionHandler (EC-40.1)
│   │   └── ErrorCodes.cs                ERROR_LOGIN_FAILED, ERROR_EMAIL_VOID, ...
│   │                                    ⚠️ TODAVÍA NO EXISTE: hoy los códigos se pasan
│   │                                       como literal a DomainException. Cuando se
│   │                                       escriba, los códigos salen de
│   │                                       logica-de-negocio.md, no se inventan (EC-80.2)
│   ├── Users/
│   │   ├── User.cs                  [HOY] UserId, Email, Username, PasswordHash,
│   │   │                                  IsVerified. Y nada más: NO hay created_at
│   │   └── UserRules.cs             [CU-01] RN-10.3: formato del correo (RFC 5322).
│   │                                [CU-02] RN-20.1: correo y contraseña no vacíos.
│   │                                        SOLO eso: RN-10.1 y RN-10.2 son de
│   │                                        UNICIDAD, o sea de BBDD, y Domain no la
│   │                                        toca (EC-40.1).
│   │                                        No existe ninguna RN de longitud ni de
│   │                                        complejidad de contraseña: no inventarla
│   │                                        (EC-80.2).
│   │                                        ⚠️ EC-60.1: test OBLIGATORIO aquí
│   ├── Sessions/                    [HOY] Session, RefreshToken, SessionRevocationReason
│   ├── Catalog/                     [HOY] CatalogItem, CatalogTerm,
│   │                                      CatalogTermSynonym, ProductAttribute
│   ├── PointsOfSale/                [HOY] Site, UserSite, Poi
│   ├── Pricing/                     [HOY] SiteProduct, Price, MatchStatus
│   ├── ShoppingLists/               [HOY] ShoppingList, ShoppingListItem
│   └── Layouts/
│       ├── Layout.cs                [HOY] ⚠️ El ÚNICO sitio con DDD táctico: el plano
│       │                                  se autovalida. Aquí van las invariantes de
│       │                                  diseño-tfg.md#planos-validacion
│       ├── LayoutCell.cs            [CU-07] el objeto de valor de una celda:
│       │                                    id, posx, posy, width, height, products
│       ├── LayoutCellKind.cs        [CU-07] 0 vacío · 1 entrada · 2 pasillo ·
│       │                                    3 zona de producto · 4 no transitable ·
│       │                                    5 cobro · 6 baños
│       ├── LayoutValidationResult.cs [CU-07] EC-50.5: se DEVUELVE, no se lanza
│       └── PoiLayout.cs, UserLayout.cs, Upvote.cs   [HOY]
│
├── Tfg.Application/                 ← Casos de uso y PUERTOS. Referencia a Domain.
│   │                                  No conoce EF Core más allá de DbSet<T>, ni HTTP.
│   ├── Common/
│   │   ├── Interfaces/
│   │   │   ├── IAppDbContext.cs     [HOY] hoy: Users, Sessions, RefreshTokens
│   │   │   │                              + SaveChangesAsync. Los dos últimos los
│   │   │   │                              añadió INF-01, para RN-20.3/.4/.5
│   │   │   ├── IPasswordHasher.cs   [HOY]
│   │   │   ├── ITokenService.cs     [CU-02] emitir JWT, generar y hashear el secreto
│   │   │   │                                del token de refresco (RN-SEG-02)
│   │   │   ├── ICurrentUser.cs      [CU-06] quién pide, SIN que Application vea
│   │   │   │                                HttpContext (que es un tipo de ASP.NET)
│   │   │   ├── IPlaceLookup.cs      [CU-10] Google Maps: resolver un Place ID
│   │   │   ├── IPriceScraper.cs     [SIN CU]
│   │   │   ├── IRecipeSuggester.cs  [SIN CU]
│   │   │   └── ICoOccurrenceQuery.cs [SIN CU] consulta compleja: no cabe en IAppDbContext
│   │   ├── Models/
│   │   │   └── PagedResult.cs           paginación de CU-14 y CU-16
│   │   │                                ⚠️ NO hay Result.cs ni Error.cs: por EC-50.5
│   │   │                                   un manejador devuelve su salida y lanza
│   │   │                                   DomainException cuando una RN no se cumple
│   │   └── Behaviors/
│   │       └── (vacío por ahora — sin MediatR no hay pipeline de comportamientos)
│   │
│   ├── Users/                       ← EC-40.6: UN DIRECTORIO POR CASO DE USO
│   │   ├── RegisterUser/            [CU-01]
│   │   │   ├── RegisterUserCommand.cs      la entrada (record): Username, Email,
│   │   │   │                               Password — los tres campos de CU-01 paso 2
│   │   │   ├── RegisterUserHandler.cs      la lógica. /// cita CU-01 (EC-70.1).
│   │   │   │                               Aquí van RN-10.1 y RN-10.2 (unicidad)
│   │   │   └── RegisterUserResult.cs       la salida
│   │   ├── LoginUser/               [CU-02] RN-20.1/.2/.3
│   │   ├── RefreshSession/          RN-20.4  ⚠️ NO es un CU: no lo inicia ningún
│   │   │                                        actor, lo dispara el cliente al
│   │   │                                        caducar el token de acceso
│   │   ├── LogoutUser/              [CU-03] RN-20.5 motivo Logout
│   │   ├── ChangePassword/          [CU-04] RN-20.5 motivo PasswordChanged
│   │   ├── DeleteAccount/           [CU-05] RN-70
│   │   └── GetUserProfile/          [CU-06]
│   │
│   ├── Layouts/
│   │   ├── CreateLayout/            [CU-07] patrón "ID First": inserta con
│   │   │                                    is_active = FALSE y devuelve el layout_id
│   │   ├── UpdateLayout/            [CU-08] autoguardado
│   │   ├── ForkLayout/              [CU-09]
│   │   ├── LinkLayoutToPoi/         [CU-10] RN-40.1
│   │   ├── PublishLayout/           [CU-11] is_active = TRUE
│   │   ├── ImportLayout/            [CU-12] a [Tu Biblioteca]
│   │   ├── DeleteLayout/            [CU-13] RN-70.5
│   │   ├── GetLibrary/              [CU-14]
│   │   ├── GetLayout/               [CU-15]
│   │   ├── ListLayoutsByPoi/        [CU-16]
│   │   └── ToggleUpvote/            [CU-17] RN-40.2
│   │
│   ├── ShoppingLists/               [SIN CU] crear, añadir/quitar ítem, autocompletar
│   ├── Pricing/                     [SIN CU] escanear, comparar
│   ├── Recommendations/             [SIN CU] co-ocurrencia, sugerir receta
│   ├── Routing/                     [SIN CU] plano → grafo → recorrido
│   └── DependencyInjection.cs       AddApplication(): registra los manejadores
│                                    (todos Scoped: dependen de IAppDbContext)
│
├── Tfg.Infrastructure/              ← Los ADAPTADORES. Referencia a Application.
│   ├── Persistence/
│   │   ├── AppDbContext.cs          [HOY] implementa IAppDbContext
│   │   ├── CatalogSeeder.cs         [HOY]
│   │   ├── Configurations/          [HOY] 18 ficheros, uno por entidad
│   │   ├── Migrations/              [HOY] 4 migraciones
│   │   ├── Queries/                     ⚠️ SOLO donde hay complejidad REAL
│   │   │   ├── CoOccurrenceQuery.cs     [SIN CU] SQL a mano: el recomendador
│   │   │   └── LayoutsByPoiQuery.cs     [CU-16] plano + votos + autor en un viaje
│   │   └── Interceptors/
│   │       └── AuditInterceptor.cs      (opcional) created_at / updated_at automáticos
│   ├── Identity/
│   │   ├── Argon2PasswordHasher.cs  [HOY] RN-SEG-01
│   │   ├── JwtTokenService.cs       [CU-02] implementa ITokenService
│   │   ├── JwtOptions.cs            [CU-02] patrón de opciones
│   │   ├── HttpContextCurrentUser.cs [CU-06] implementa ICurrentUser
│   │   └── RefreshTokenGenerator.cs [CU-02] RN-SEG-02: secreto aleatorio +
│   │                                        SHA-256 hexadecimal de 64 caracteres
│   ├── Scraping/                    [SIN CU] AngleSharp, un adaptador por sitio
│   ├── Maps/                        [CU-10] cliente de Google Maps
│   ├── Ai/                          [SIN CU] cliente del modelo para recetas
│   ├── BackgroundJobs/
│   │   ├── PriceScrapingService.cs      [SIN CU] BackgroundService + PeriodicTimer
│   │   └── InactiveLayoutPurgeService.cs [CU-07] purga las filas is_active = FALSE
│   │                                             de más de un día (patrón ID First)
│   └── DependencyInjection.cs       [HOY] AddInfrastructure() — composition root
│
└── Tfg.Api/                         ← Controladores y arranque.
    ├── Controllers/
    │   ├── AuthController.cs        [CU-01..04] + el refresco de RN-20.4
    │   ├── UsersController.cs       [CU-05, CU-06]
    │   ├── LayoutsController.cs     [CU-07..11, CU-15]
    │   ├── LibraryController.cs     [CU-12, CU-13, CU-14]
    │   ├── PoisController.cs        [CU-16, CU-17]
    │   ├── ShoppingListsController.cs  [SIN CU]
    │   ├── CatalogController.cs        [SIN CU] autocompletado (índice gin_trgm_ops)
    │   └── PricesController.cs         [SIN CU]
    ├── Contracts/                   ← DTOs de HTTP, separados de los Command
    │   ├── Auth/  LoginRequest.cs, LoginResponse.cs, RefreshRequest.cs, ...
    │   └── Layouts/ CreateLayoutRequest.cs, LayoutResponse.cs, ...
    ├── Middleware/
    │   ├── AppExceptionHandler.cs       IExceptionHandler → ProblemDetails
    │   └── RequestIdMiddleware.cs       identificador por petición para trazas
    ├── Program.cs                   [HOY]
    ├── appsettings.json             [HOY]
    └── appsettings.Development.json [HOY]
```

> **Nota sobre las rutas HTTP.** En los ejemplos uso rutas en inglés (`/api/layouts`,
> `/api/library`). **EC-10.3** manda identificadores en inglés y menciona tipos, métodos, variables,
> tablas y ficheros; los segmentos de URL no aparecen en la lista. Lo he interpretado en ese sentido
> por coherencia con `layouts`, `pois` y `user_layouts`, que ya son inglés en la base de datos, pero
> **es una convención que conviene fijar por escrito antes del primer controlador**.

---

# Parte 2 — Middleware: qué escribir y qué no

Volviendo a tu pregunta original, con la respuesta completa:

| Pieza | ¿La escribes tú? | Comentario |
|---|---|---|
| **Validación del JWT** | **NO** | Es el `AuthenticationMiddleware` de ASP.NET Core. Se configura con `AddAuthentication().AddJwtBearer(...)` en la fase 1 y se activa con `app.UseAuthentication()` en la fase 2. El paquete `Microsoft.AspNetCore.Authentication.JwtBearer` ya está en `Tfg.Api.csproj` |
| **Comprobación de `[Authorize]`** | **NO** | `app.UseAuthorization()`, ya presente en `Program.cs` |
| **CORS, HTTPS, ficheros estáticos, límite de tasa** | **NO** | Todos de serie |
| `AppExceptionHandler` | **SÍ** | Traduce las excepciones de dominio a `ProblemDetails` |
| `RequestIdMiddleware` | **SÍ** | Correlaciona las líneas de log de una misma petición |

Sobre el manejador de excepciones hay un matiz que merece la pena. `file_structure.md` lo llama
`ExceptionHandlingMiddleware.cs`, nombre de la forma clásica. Desde .NET 8 existe una mejor:
implementar `IExceptionHandler`.

Y **ya está escrito**: lo trajo el commit `bac2245` (INF-02). Este es el código real, recortado:

```csharp
// Tfg.Api/Middleware/AppExceptionHandler.cs                              [HOY]
public sealed class AppExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, code) = Describe(exception);

        if (exception is DomainException)
        {
            // Tráfico normal: un login fallido no es una incidencia del servidor, y
            // registrarlo como error acaba haciendo que se ignore el log entero.
            logger.LogInformation("Regla de negocio incumplida: {Code}", code);
        }
        else
        {
            // EC-50.2: nunca se captura y se descarta en silencio.
            logger.LogError(exception, "Excepción no prevista; se responde {Code}", code);
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = statusCode,
                Extensions = { ["code"] = code },   // ← EC-50.1: el código va AQUÍ
            },
        });
    }

    private static (int StatusCode, string Code) Describe(Exception exception)
    {
        if (exception is not DomainException domainException)
        {
            // Nada del mensaje ni de la traza de una excepción imprevista sale al cliente.
            return (StatusCodes.Status500InternalServerError, "ERROR_INTERNAL");
        }

        var statusCode = domainException.Kind switch      // ← la tabla de traducción
        {
            DomainErrorKind.Validation => StatusCodes.Status400BadRequest,
            DomainErrorKind.Unauthenticated => StatusCodes.Status401Unauthorized,
            DomainErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            DomainErrorKind.NotFound => StatusCodes.Status404NotFound,
            DomainErrorKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        };

        return (statusCode, domainException.Code);
    }
}
```

Fíjate en dónde va el código de error: en la extensión de primer nivel `code`, **no** en `title` ni
en `type`. Lo manda EC-50.1, y la razón es que el frontend decide el mensaje a partir del código, sin
interpretar cadenas de texto que cambian al traducirlas.

Y fíjate en `Describe`: es el único sitio de todo el backend donde `DomainErrorKind` se convierte en
un número HTTP. Eso es lo que permite que `Tfg.Domain` no sepa que existe HTTP (EC-40.1) sin perder
la capacidad de responder 409 en vez de 400 cuando el fallo es un choque de unicidad.

Dos ventajas sobre el middleware clásico: se registra en la **fase 1**
(`builder.Services.AddExceptionHandler<AppExceptionHandler>()`) y lo activa el
`app.UseExceptionHandler()` que **ya está** en `Program.cs`, sin tocar la fase 2; y puedes encadenar
varios, que se prueban en orden hasta que uno devuelve `true`.

Un apunte que ata esto con la arquitectura, y que conviene leer despacio porque es contraintuitivo:
por **EC-50.5** el incumplimiento de una `RN-NN` **se lanza**, no se devuelve. Un login con
contraseña incorrecta lanza `DomainException(Unauthenticated, "ERROR_LOGIN_FAILED")`. Así que este
manejador **no** es la red de seguridad para lo raro: es la **vía normal** por la que sale del
backend cualquier error de negocio.

La alternativa —que un manejador devuelva un objeto `Result` con `IsSuccess` / `Error` y que cada
llamante lo propague— se consideró y se descartó. El argumento de EC-50.5 merece citarse entero,
porque es una asimetría de fallos, no una cuestión de estilo:

> Devolverlo obligaría a que cada manejador y cada controlador lo propagasen a mano, y **olvidar esa
> propagación produce un 200 con un cuerpo vacío, en silencio**, mientras que olvidar una excepción
> produce un 500 registrado.

Y el coste, que es lo primero que uno objeta: entre 10 y 50 µs por excepción, frente a los ~50 ms que
RN-SEG-01 ya gasta en Argon2id en cada login. Irrelevante.

Lo que **sí** se devuelve son los fallos de las *primitivas* —parseo, verificación, conversión—, con
patrón `TryParse` o con un resultado explícito. La referencia que ya existe en el repositorio es
`Argon2PasswordHasher.TryParse`, y el otro caso previsto es `LayoutValidationResult`: una cadena PHC
malformada o un plano inválido son datos que el llamante tiene que **inspeccionar**, y envolverlos en
una excepción obligaría a un `try` en el flujo normal.

---

# Parte 3 — Anatomía de un caso de uso

El patrón se repite en los 17 casos de uso, así que vale la pena verlo entero una vez. Ejemplo con
CU-01 (registro de usuario).

### 3.1 El comando — la entrada

```csharp
// Tfg.Application/Users/RegisterUser/RegisterUserCommand.cs
namespace Tfg.Application.Users.RegisterUser;

/// <summary>Datos de entrada del registro de usuario (CU-01).</summary>
/// <param name="Username">Nombre de usuario. Su unicidad es RN-10.1.</param>
/// <param name="Email">Correo electrónico. Su formato es RN-10.3; su unicidad, RN-10.2.</param>
/// <param name="Password">Contraseña en claro. Nunca se persiste ni se registra en logs.</param>
public record RegisterUserCommand(string Username, string Email, string Password);
```

Un `record` porque es un contenedor de datos inmutable: comparación por valor y sin comportamiento.

**Los campos salen del caso de uso, no de la intuición.** CU-01, paso 2, dice literalmente que el
cliente ve tres campos obligatorios: «Nombre de usuario (\*)», «Correo electrónico (\*)» y
«Contraseña (\*)». Los tres van al comando. Es fácil escribir este `record` de memoria con solo
correo y contraseña —es la forma canónica del registro en cualquier tutorial— y descubrir el
`Username` tres clases más tarde, cuando el `INSERT` falla porque la columna es `NOT NULL`.

**Por qué no se reutiliza el DTO de HTTP.** El `RegisterRequest` de `Tfg.Api/Contracts/` y el
`RegisterUserCommand` de `Application` pueden parecer idénticos hoy, pero son cosas distintas: el
primero es el contrato con el cliente, gobernado por compatibilidad hacia atrás; el segundo es la
entrada de la lógica. Fundirlos hace que cualquier cambio en la lógica sea un cambio de contrato
público.

### 3.2 Las reglas de dominio — dónde se parte CU-01 en dos

Antes del manejador hay que resolver una pregunta que decide el reparto: **¿qué parte de la
validación cabe en `Domain` y qué parte no?**

El criterio es mecánico, y sale de EC-40.1: `Tfg.Domain` no referencia EF Core. Por tanto **una
regla que necesite mirar la tabla `users` no puede vivir en `Domain`**, por mucho que hable de
usuarios. Aplicado a la decena RN-10:

| Regla | Qué exige | Código de error | ¿Necesita la BBDD? | ¿Dónde vive? |
|---|---|---|---|---|
| RN-10.1 | El `username` no existe ya, ignorando mayúsculas | `ERROR_USER_ALREADY_EXISTS` | **Sí** | Manejador |
| RN-10.2 | El correo no existe ya | `ERROR_EMAIL_ALREADY_EXISTS` | **Sí** | Manejador |
| RN-10.3 | El correo cumple RFC 5322: tiene `@`, sin espacios, dominio válido | `ERROR_EMAIL_INVALID` | No | `UserRules` |

O sea: **dos de las tres reglas de la decena son de unicidad**, y la unicidad es una pregunta a la
base de datos. A `UserRules` le queda, para CU-01, exactamente una regla.

```csharp
// Tfg.Domain/Users/UserRules.cs
namespace Tfg.Domain.Users;

/// <summary>
/// Reglas de formato de los datos de usuario. Solo mira los valores que recibe:
/// las reglas de unicidad (RN-10.1, RN-10.2) necesitan la base de datos y viven
/// en el manejador del caso de uso.
/// </summary>
public static class UserRules
{
    /// <summary>
    /// RN-10.3: el correo debe cumplir el estándar RFC 5322.
    /// </summary>
    /// <exception cref="DomainException">
    /// <c>ERROR_EMAIL_INVALID</c> si el correo no cumple la regla.
    /// </exception>
    public static void EnsureEmailIsValid(string email)
    {
        if (!EsCorreoValido(email))
        {
            throw new DomainException(DomainErrorKind.Validation, "ERROR_EMAIL_INVALID");
        }
    }
}
```

**Por qué es `void` y lanza, y no un objeto con `IsFailure` y `Error`.** Es la aplicación directa de
EC-50.5, que ya vimos en la Parte 2: el incumplimiento de una `RN-NN` se lanza. La firma alternativa
—`ValidationResult Validate(...)` con `IsFailure`, `Error`— obliga al manejador a comprobar el
resultado, y **olvidar esa comprobación no rompe nada visiblemente**: el registro seguiría adelante
con un correo inválido y devolvería 201. Con `EnsureEmailIsValid`, olvidar la llamada es un error
distinto —no se valida— pero llamarla y no mirar el retorno es imposible.

`DomainException` vive en `Tfg.Domain.Common`, así que `Domain` puede lanzarla sin dependencias
nuevas: es exactamente para lo que se diseñó.

> **Ojo, matiz sin cerrar en `docs/`:** EC-50.5 habla del incumplimiento *«detectado en un manejador
> de `Application`»*. Que una clase de `Domain` lance directamente es coherente con el resto de la
> regla y con dónde está puesta `DomainException`, pero **no está escrito con esas palabras**. La
> otra lectura posible es que `UserRules` exponga `bool IsEmailValid(string)` y que sea el manejador
> quien lance. Merece una frase en `CODING_STANDARDS.md` antes del primer `UserRules.cs`.

**Y aquí, test obligatorio.** EC-60.1 exige tests en tres sitios, y el primero es «reglas `RN-NN`
implementadas en `Domain`». `UserRules` es literalmente ese caso: `Assert.Throws<DomainException>`
para los correos malformados y una llamada sin excepción para los válidos. Fíjate en la forma que
tiene esta clase —estática, sin dependencias, sin BBDD— y en lo trivial que resulta probarla: no es
casualidad, es la consecuencia de haberla dejado en `Domain`.

**Lo que NO está en ninguna regla.** No existe en `docs/logica-de-negocio.md` ninguna regla de
longitud mínima ni de complejidad de contraseña. La única exigencia sobre la contraseña en el
registro es RN-SEG-01, que dice cómo hashearla, no cómo debe ser. Si quieres pedir ocho caracteres y
un dígito, **primero se escribe la RN** (EC-70.3) y luego se programa; inventarla aquí es lo que
prohíbe EC-80.2. Lo mismo con «campos no vacíos»: RN-20.1 lo exige, pero su trazabilidad lista
**solo CU-02**. En CU-01 la presencia de los campos la cubre el flujo alternativo 4a sin código de
error asociado, y en la práctica la resuelve `[ApiController]` con las anotaciones de datos del DTO,
que es lo que contempla EC-50.3.

### 3.3 El manejador — la lógica

```csharp
// Tfg.Application/Users/RegisterUser/RegisterUserHandler.cs
using Microsoft.EntityFrameworkCore;
using Tfg.Application.Common.Interfaces;
using Tfg.Domain.Common;
using Tfg.Domain.Users;

namespace Tfg.Application.Users.RegisterUser;

/// <summary>
/// Manejador de CU-01 (registro de usuario). Valida el formato del correo según
/// RN-10.3, comprueba la unicidad del nombre de usuario (RN-10.1) y del correo
/// (RN-10.2), y persiste el usuario con la contraseña hasheada según RN-SEG-01.
/// </summary>
public sealed class RegisterUserHandler(IAppDbContext db, IPasswordHasher hasher)
{
    public async Task<RegisterUserResult> HandleAsync(
        RegisterUserCommand command, CancellationToken ct)
    {
        // RN-10.3: formato del correo. Lanza ERROR_EMAIL_INVALID si no cumple.
        UserRules.EnsureEmailIsValid(command.Email);

        // EC-50.4: guardas al principio y siempre con llaves.
        // RN-10.1: unicidad del nombre de usuario, ignorando mayúsculas y minúsculas.
        var usernameTaken = await db.Users
            .AnyAsync(u => u.Username.ToLower() == command.Username.ToLower(), ct);

        if (usernameTaken)
        {
            throw new DomainException(DomainErrorKind.Conflict, "ERROR_USER_ALREADY_EXISTS");
        }

        // RN-10.2: unicidad del correo.
        var emailTaken = await db.Users
            .AnyAsync(u => u.Email == command.Email, ct);

        if (emailTaken)
        {
            throw new DomainException(DomainErrorKind.Conflict, "ERROR_EMAIL_ALREADY_EXISTS");
        }

        var user = new User
        {
            Username = command.Username,
            Email = command.Email,
            PasswordHash = hasher.Hash(command.Password),   // RN-SEG-01
            IsVerified = false,                             // post-condición 1 de CU-01
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return new RegisterUserResult(user.UserId, user.Username, user.Email);
    }
}
```

Siete cosas que fijarse, y todas son reglas del proyecto en acción:

1. **El `///` cita CU-01 y las RN, con los números correctos** — EC-70.1 y EC-30.4. Escribir
   «RN-10.4» porque suena bien es peor que no citar nada: el número falso sobrevive al revisor.
2. **Depende de interfaces**, nunca de `AppDbContext` ni de `Argon2PasswordHasher` — EC-40.5.
3. **Lanza, no devuelve `Result<T>`** — EC-50.5. El tipo de retorno es `Task<RegisterUserResult>` a
   secas, y el camino de error no aparece en la firma.
4. **No hay `TimeProvider`.** La tabla `users` tiene cinco columnas —`user_id`, `email`, `username`,
   `password_hash`, `is_verified`— y ninguna es una fecha. Un manejador solo pide reloj si tiene
   plazos que calcular; el que sí lo necesita es el de CU-02 (Ejemplo B), por los topes de RN-20.3.
5. **`CancellationToken` hasta el fondo.** Si el cliente cierra el navegador, ASP.NET Core lo
   cancela y la consulta a PostgreSQL se aborta en vez de seguir consumiendo una conexión.
6. **`AnyAsync` y no `FirstOrDefaultAsync(...) != null`.** El primero genera un `EXISTS` y no trae
   datos; el segundo trae la fila entera para tirarla.
7. **`Add` y `SaveChangesAsync` son dos pasos.** Ver la Parte 4.

> **El error típico: confiar la unicidad al índice `UNIQUE`.**
> `UserConfiguration.cs` ya declara `HasIndex(u => u.Email).IsUnique()`, así que uno se pregunta para
> qué sirve el `AnyAsync`. Sirve para **producir el código de error correcto**: sin él, el correo
> duplicado sale como `DbUpdateException` desde `SaveChangesAsync`, `AppExceptionHandler` no la
> reconoce como `DomainException` y el cliente recibe un 500 con `ERROR_INTERNAL` en vez de un 409
> con `ERROR_EMAIL_ALREADY_EXISTS`.
>
> Y al revés: el índice tampoco sobra. Entre el `AnyAsync` y el `SaveChangesAsync` caben dos
> registros simultáneos con el mismo correo; los dos ven la tabla limpia y los dos siguen adelante.
> El índice es la red de seguridad de esa carrera. La comprobación explícita da el mensaje bueno en
> el 99,9 % de los casos; el índice impide el dato corrupto en el 0,1 % restante.

> **Hueco de especificación: `RN-10.1` pide unicidad «ignorando mayúsculas y minúsculas», pero el
> índice no lo hace.** `UserConfiguration.cs:41` declara `HasIndex(u => u.Username).IsUnique()` sin
> más, y PostgreSQL compara texto de forma sensible a mayúsculas: `Alan` y `alan` conviven en la
> tabla sin violar el índice. El `ToLower()` del manejador cumple la regla en el camino normal, pero
> deja la red de seguridad agujereada. Las salidas son un índice funcional sobre `lower(username)`,
> el tipo `citext`, o relajar la regla — y hay que **decidirlo en `arquitectura-de-datos.md`**, no
> aquí.

> **Hueco de especificación: la post-condición 3 de CU-01.** Dice que, tras registrarse, *«el usuario
> pasa a tener una sesión iniciada mediante un token JWT»*. Eso significa que el registro emite
> sesión, y entonces `RegisterUserResult` no puede ser `(UserId, Username, Email)`: tendría que
> llevar los tokens, como el `LoginResult` del Ejemplo B, y el manejador necesitaría `ITokenService`
> y `TimeProvider`. La alternativa es que el frontend encadene un login inmediatamente después.
>
> La tarjeta `CU-01` de [`10-backlog.md`](./10-backlog.md) ya se decanta —*«iniciar sesión es CU-02,
> no parte de esta tarjeta»*— y es la opción que sigue el manejador de arriba. Pero eso es una
> decisión tomada en unos apuntes, y `docs/` manda: mientras la post-condición 3 siga escrita como
> está en `especificacion-funcional.md`, la especificación y el código dicen cosas distintas. Hay que
> arreglar uno de los dos, y por EC-70.3 se arregla primero el documento.

### 3.4 El controlador — traducir HTTP

```csharp
// Tfg.Api/Controllers/AuthController.cs
[ApiController]
[Route("api/auth")]
public class AuthController(
    RegisterUserHandler registerUser,
    LoginUserHandler loginUser) : ControllerBase
{
    /// <summary>Registro de usuario (CU-01).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await registerUser.HandleAsync(
            new RegisterUserCommand(request.Username, request.Email, request.Password), ct);

        // EC-40.2: el controlador NO decide nada de negocio. Solo traduce.
        return CreatedAtAction(nameof(GetProfile), new { id = result.UserId }, result);
    }
}
```

**Mira lo que NO hay aquí: la rama de error.** No hay `if`, no hay ternario, no hay `Problem(...)`.
Si `HandleAsync` lanza `DomainException`, este método ni se entera: la excepción sube por la pila
hasta el `UseExceptionHandler()` de `Program.cs`, que se la pasa a `AppExceptionHandler`, que la
convierte en un `ProblemDetails` con su `code` y su código de estado. Eso es lo que compra EC-50.5, y
es la diferencia práctica más visible frente al patrón `Result`: con `Result`, esta rama habría que
escribirla —y mantenerla coherente— en **cada uno de los 17 controladores**.

**EC-40.2 en una frase: el controlador no contiene lógica.** Su trabajo es traducir HTTP a comando,
llamar al manejador, y traducir el resultado a HTTP. Si te ves escribiendo un `if` sobre datos de
negocio en un controlador, ese `if` pertenece al manejador.

Nota sobre la validación: `[ApiController]` valida automáticamente las anotaciones de datos del
`RegisterRequest` y devuelve un `ValidationProblemDetails` 400 antes de entrar al método. Eso cubre
la forma (campo obligatorio, longitud máxima). Las **reglas de negocio** —RN-10.3 y el formato del
correo— viven en `UserRules`, dentro de `Domain`, y las evalúa el manejador. Es EC-50.3: la
validación autoritativa es la del servidor, y la de negocio no vive en la capa HTTP.

---

# Parte 4 — `IAppDbContext` en la práctica

Recordatorio de qué es hoy:

```csharp
public interface IAppDbContext
{
    /// <summary>Tabla <c>users</c>.</summary>
    DbSet<User> Users { get; }

    /// <summary>Tabla <c>sessions</c>: familias de sesión (RN-20.3, RN-20.5).</summary>
    DbSet<Session> Sessions { get; }

    /// <summary>Tabla <c>refresh_tokens</c>: cadena de rotación de cada familia (RN-20.4).</summary>
    DbSet<RefreshToken> RefreshTokens { get; }

    /// <summary>Confirma los cambios pendientes en la unidad de trabajo.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

Y **cómo crece**: cada vez que un caso de uso nuevo necesita una tabla, se añade su `DbSet` aquí. No
se añaden los dieciocho de golpe «por si acaso» — eso es EC-10.2 (ninguna abstracción sin usos
reales). `Sessions` y `RefreshTokens` los añadió INF-01 precisamente así, empujados por CU-02; para
CU-07 hará falta `Layouts`, y así sucesivamente.

### El modelo mental: unidad de trabajo

`IAppDbContext` **no es** una pasarela a la base de datos donde cada llamada es un viaje. Es una
**unidad de trabajo**:

```text
  ┌─ Comienza la petición HTTP ──────────────────────────────────┐
  │  El contenedor crea UN AppDbContext para este ámbito         │
  │                                                              │
  │  db.Users.Add(u)          ← no toca la BBDD. Anota "insertar"│
  │  u.Email = "x@y.z"        ← no toca la BBDD. Anota "modificar"│
  │  db.Layouts.Remove(l)     ← no toca la BBDD. Anota "borrar"  │
  │                                                              │
  │  await db.SaveChangesAsync(ct)   ⚡ AQUÍ va a la BBDD, con   │
  │                                     TODO en una transacción  │
  └──────────────────────────────────────────────────────────────┘
```

Las consultas (`ToListAsync`, `AnyAsync`, `FirstOrDefaultAsync`) **sí** viajan en el momento. Las
modificaciones se acumulan hasta `SaveChangesAsync`, y ese `SaveChangesAsync` es **atómico**: EF Core
lo envuelve en una transacción implícita. O se guarda todo, o no se guarda nada.

---

## Ejemplo A — Lectura pura: `AsNoTracking`

**Caso: CU-15, acceso y visualización de un plano.**

```csharp
/// <summary>Manejador de CU-15 (acceso y visualización de un plano).</summary>
public class GetLayoutHandler(IAppDbContext db)
{
    public async Task<LayoutResponse> HandleAsync(
        GetLayoutQuery query, CancellationToken ct)
    {
        var layout = await db.Layouts
            .AsNoTracking()                                   // ← ①
            .Where(l => l.LayoutId == query.LayoutId && l.IsActive)
            .Select(l => new LayoutResponse(                  // ← ②
                l.LayoutId,
                l.Name,
                l.Cells,
                l.CreatedAt))
            .FirstOrDefaultAsync(ct);                         // ← ③

        return layout
            // ⚠️ ERROR_LAYOUT_NOT_FOUND NO está en logica-de-negocio.md. Ni RN-30
            //    ni RN-40 definen códigos de error. Hay que escribirlos antes de
            //    programar CU-15 (EC-80.2).
            ?? throw new DomainException(DomainErrorKind.NotFound, "ERROR_LAYOUT_NOT_FOUND");
    }
}
```

**① `AsNoTracking()`** — por defecto EF Core guarda una copia de cada entidad leída para detectar
cambios después. Si solo vas a leer, esa copia es memoria y CPU tirados. En una consulta de lectura
pura, ponlo **siempre**. Regla práctica: *si no vas a llamar a `SaveChangesAsync`, `AsNoTracking`*.

**② `Select` antes de materializar** — el `Select` se traduce a la lista de columnas del `SELECT` de
SQL. Sin él traerías la fila entera, con el JSONB de las celdas incluido, para quedarte con cuatro
campos. Se llama *proyección* y es la optimización más rentable en EF Core.

**③ El orden importa: `Where` antes de `FirstOrDefaultAsync`** — todo lo que va antes de un método
`...Async` se traduce a SQL y se ejecuta en PostgreSQL. El método `Async` es el que dispara el viaje
y materializa el resultado.

> **El error típico: la evaluación en cliente**
> ```csharp
> // ❌ Trae TODOS los planos de la tabla a memoria y filtra en C#
> var planos = (await db.Layouts.ToListAsync(ct))
>     .Where(l => l.IsActive);
>
> // ✅ Filtra en PostgreSQL
> var planos = await db.Layouts
>     .Where(l => l.IsActive)
>     .ToListAsync(ct);
> ```
> El `ToListAsync` del primero corta la traducción a SQL: a partir de ahí ya son objetos en memoria y
> el `Where` es LINQ to Objects. Con diez filas no lo notas; con diez mil, tu servidor se queda sin
> memoria. La señal de alarma es **cualquier `ToListAsync` que no sea la última operación de la
> cadena**.

---

## Ejemplo B — Escritura: varias tablas, un `SaveChangesAsync`

**Caso: CU-02, inicio de sesión. RN-20.3 exige crear la sesión y su primer token.**

```csharp
/// <summary>
/// Manejador de CU-02 (inicio de sesión). Valida credenciales según RN-20.1 y
/// RN-20.2 y emite la sesión según RN-20.3.
/// </summary>
public class LoginUserHandler(
    IAppDbContext db,
    IPasswordHasher hasher,
    ITokenService tokens,
    TimeProvider clock)
{
    public async Task<LoginResult> HandleAsync(
        LoginCommand command, CancellationToken ct)
    {
        // RN-20.1: correo y contraseña no vacíos, y el correo con formato de RN-10.3.
        UserRules.EnsureCredentialsArePresent(command.Email, command.Password);

        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == command.Email, ct);

        // RN-20.2: el MISMO error si el correo no existe o la contraseña falla.
        // Distinguirlos revelaría qué correos están registrados.
        if (user is null || !hasher.Verify(command.Password, user.PasswordHash))
        {
            throw new DomainException(DomainErrorKind.Unauthenticated, "ERROR_LOGIN_FAILED");
        }

        var now = clock.GetUtcNow();

        // RN-20.3, condición 2: la familia, con tope absoluto de 30 días.
        var session = new Session
        {
            UserId = user.UserId,
            CreatedAt = now,
            AbsoluteExpiresAt = now.AddDays(30),
        };
        db.Sessions.Add(session);

        // RN-20.3, condición 3: primer token, 7 días RECORTADO al tope
        // de la familia. Un token nunca sobrevive a su familia.
        var (secret, hash) = tokens.GenerateRefreshToken();        // RN-SEG-02
        var refresh = new RefreshToken
        {
            Session = session,                                     // ← ①
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = Min(now.AddDays(7), session.AbsoluteExpiresAt),
        };
        db.RefreshTokens.Add(refresh);

        // ⚡ Un solo viaje, una sola transacción: o se crean las dos filas
        //    o no se crea ninguna. Nunca un token huérfano.
        await db.SaveChangesAsync(ct);                             // ← ②

        return new LoginResult(
            AccessToken: tokens.CreateAccessToken(user, session),
            RefreshToken: secret);                                 // ← ③
    }
}
```

**① `Session = session` en vez de `SessionId = session.SessionId`** — en este punto `session.SessionId`
todavía vale `0`: PostgreSQL no ha asignado el identificador porque aún no se ha insertado nada.
Asignando la **referencia al objeto**, EF Core deduce el orden (primero la sesión, luego el token) y
rellena la clave ajena por ti. Requiere que la entidad tenga la propiedad de navegación configurada.

**② Un solo `SaveChangesAsync` para las dos filas** — esto es lo que da atomicidad. Con dos llamadas
separadas serían dos transacciones, y un fallo entre ambas dejaría una sesión sin token: un usuario
con sesión abierta que no puede refrescar nunca.

**③ El secreto se devuelve, no se guarda** — en `refresh_tokens` solo va el hash. RN-SEG-02. El
secreto en claro existe únicamente en esta respuesta HTTP y en el cliente.

> **El error típico: `SaveChangesAsync` dentro de un bucle**
> ```csharp
> // ❌ N viajes, N transacciones
> foreach (var item in items) { db.ListItems.Add(item); await db.SaveChangesAsync(ct); }
>
> // ✅ 1 viaje, 1 transacción
> foreach (var item in items) { db.ListItems.Add(item); }
> await db.SaveChangesAsync(ct);
> ```

---

## Ejemplo C — Leer, modificar, guardar: aquí sí hay seguimiento

**Caso: CU-17, upvote y retirada de upvote.**

```csharp
/// <summary>Manejador de CU-17 (upvote y retirada de upvote). RN-40.2.</summary>
public class ToggleUpvoteHandler(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
{
    public async Task<UpvoteResult> HandleAsync(
        ToggleUpvoteCommand command, CancellationToken ct)
    {
        // RN-40.2: el voto es por PAR plano-POI, no por plano. Un mismo plano
        // puede ser preciso para un POI y no para otro.
        var link = await db.PoiLayouts
            .AnyAsync(pl => pl.LayoutId == command.LayoutId
                         && pl.PoiId == command.PoiId, ct);

        if (!link)
        {
            // ⚠️ Código pendiente de escribir en RN-40 (EC-80.2), igual que en el Ejemplo A.
            throw new DomainException(DomainErrorKind.NotFound, "ERROR_LINK_NOT_FOUND");
        }

        // ⚠️ SIN AsNoTracking: vamos a modificar, necesitamos el seguimiento.
        var existing = await db.Upvotes
            .FirstOrDefaultAsync(u => u.UserId == currentUser.UserId
                                   && u.LayoutId == command.LayoutId
                                   && u.PoiId == command.PoiId, ct);

        if (existing is not null)
        {
            db.Upvotes.Remove(existing);          // retirada
        }
        else
        {
            db.Upvotes.Add(new Upvote { ... });   // upvote
        }

        await db.SaveChangesAsync(ct);
        return new UpvoteResult(IsUpvoted: existing is null);
    }
}
```

La lección: **`AsNoTracking` es para lectura pura; si vas a modificar, no lo pongas**. Con
`AsNoTracking` el contexto no guarda copia de referencia, así que no detecta los cambios y
`SaveChangesAsync` no emite nada. Sin excepción ni aviso: simplemente no se guarda.

Fíjate también en que **no hay `db.Update(...)`**. Basta con modificar la propiedad de una entidad
con seguimiento; EF Core compara con la copia que guardó al leerla y genera el `UPDATE` solo con las
columnas que cambiaron.

---

## Ejemplo D — `ExecuteUpdateAsync`: cuando la atomicidad es el requisito

**Caso: RN-20.4, el canje del token de refresco.** La regla es explícita: *«el marcado de `used_at`
se hace condicionado a que siga siendo NULL, en una sola sentencia»*.

Con el patrón normal (leer → modificar → guardar) hay dos viajes, y entre uno y otro cabe una
petición concurrente. La ventana existe:

```text
  Pestaña A                     Pestaña B
     │ lee T3 (used_at = NULL)     │
     │                             │ lee T3 (used_at = NULL)   ← ¡las dos lo ven NULL!
     │ marca used_at, guarda       │
     │                             │ marca used_at, guarda
     ▼                             ▼
    emite T4                      emite T4'      ← DOS cadenas divergentes
```

La solución es una sentencia única, condicionada, que PostgreSQL ejecuta atómicamente:

```csharp
/// <summary>
/// Manejador del refresco (RN-20.4). No es un caso de uso: no lo inicia ningún
/// actor, lo dispara el cliente al caducar el token de acceso.
/// </summary>
public class RefreshSessionHandler(IAppDbContext db, ITokenService tokens, TimeProvider clock)
{
    public async Task<LoginResult> HandleAsync(
        RefreshCommand command, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var hash = tokens.HashRefreshToken(command.RefreshToken);   // RN-SEG-02

        var token = await db.RefreshTokens
            .AsNoTracking()
            .Include(t => t.Session)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        // RN-20.4, condición 1: no existe → MISMO error que todos los demás.
        if (token is null)
        {
            throw new DomainException(DomainErrorKind.Unauthenticated, "ERROR_REFRESH_FAILED");
        }

        // RN-20.4: existe pero ya se canjeó → REUSO. Se revoca la familia entera
        // con motivo ReuseDetected (RN-20.5, alcance 2) y se echa a los dos.
        if (token.UsedAt is not null)
        {
            await db.Sessions
                .Where(s => s.SessionId == token.SessionId && s.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.RevokedAt, now)
                    .SetProperty(x => x.RevokedReason, SessionRevocationReason.ReuseDetected),
                    ct);

            throw new DomainException(DomainErrorKind.Unauthenticated, "ERROR_REFRESH_FAILED");
        }

        // RN-20.4, condiciones 3 y 4.
        if (token.ExpiresAt <= now
            || token.Session.RevokedAt is not null
            || token.Session.AbsoluteExpiresAt <= now)
        {
            throw new DomainException(DomainErrorKind.Unauthenticated, "ERROR_REFRESH_FAILED");
        }

        // ⚡ EL CANJE ATÓMICO. UPDATE ... WHERE used_at IS NULL, un solo viaje.
        //    De dos peticiones simultáneas, solo una afecta a una fila.
        var claimed = await db.RefreshTokens
            .Where(t => t.TokenId == token.TokenId && t.UsedAt == null)   // ← la condición
            .ExecuteUpdateAsync(t => t.SetProperty(x => x.UsedAt, now), ct);

        if (claimed == 0)                     // ← perdimos la carrera
        {
            throw new DomainException(DomainErrorKind.Unauthenticated, "ERROR_REFRESH_FAILED");
        }

        // ... emitir el sucesor con expires_at = mín(ahora + 7 d, tope de la familia)
    }
}
```

**Qué es `ExecuteUpdateAsync`.** Emite directamente `UPDATE ... SET ... WHERE ...` sin cargar las
entidades ni pasar por el *change tracker*. Devuelve **el número de filas afectadas**, y ese número
es la respuesta a «¿gané la carrera?».

**Sus tres advertencias**, que son la razón de no usarlo por defecto:

1. **No pasa por `SaveChangesAsync`.** Se ejecuta inmediatamente, en su propia transacción. Si lo
   mezclas con cambios pendientes del *change tracker*, no comparten atomicidad.
2. **Deja el *change tracker* desincronizado.** Si tenías la entidad cargada con seguimiento, sigue
   viendo el valor viejo. De ahí el `AsNoTracking()` de la consulta previa.
3. **No dispara los interceptores** ni la lógica de `SaveChanges`. Si añades un `AuditInterceptor`
   que rellena `updated_at`, este camino se lo salta.

Por eso `ExecuteUpdateAsync` se reserva para dos situaciones: **atomicidad condicionada**, como aquí,
y **actualizaciones masivas** (revocar todas las sesiones de un usuario en CU-04, purgar planos
inactivos). En el resto de los casos, el patrón normal es más claro y más seguro.

> **RN-20.5 con `ExecuteUpdateAsync`** — el «todas menos esta» de CU-04:
> ```csharp
> await db.Sessions
>     .Where(s => s.UserId == userId
>              && s.SessionId != currentSessionId     // ⚠️ «menos esta»
>              && s.RevokedAt == null)                // condición 4: no pisar
>     .ExecuteUpdateAsync(s => s
>         .SetProperty(x => x.RevokedAt, now)
>         .SetProperty(x => x.RevokedReason, SessionRevocationReason.PasswordChanged), ct);
> ```
> Una sentencia, N filas. Ver `04-sessions-vs-jwt.md` §3.4 para por qué esto es imposible sin la
> tabla `sessions`.

---

## Ejemplo E — Cuándo NO usar `IAppDbContext`

`IAppDbContext` cubre el CRUD y las consultas LINQ razonables. Hay dos casos en los que se queda
corto, y `file_structure.md` los previene con `Persistence/Queries/`.

**Caso 1: SQL que LINQ no expresa bien.** El recomendador por co-ocurrencia es una autounión con
agregación:

```sql
-- Infrastructure/Persistence/Queries/CoOccurrenceQuery.cs (SQL embebido)
SELECT b.item_id, COUNT(*) AS veces
  FROM shopping_list_items a
  JOIN shopping_list_items b ON a.list_id = b.list_id
                            AND a.item_id <> b.item_id
 WHERE a.item_id = ANY(@itemsDeLaLista)
   AND b.item_id <> ALL(@itemsDeLaLista)
 GROUP BY b.item_id
 ORDER BY veces DESC
 LIMIT 10;
```

Escribir eso en LINQ es posible y sale ilegible, y no controlas el SQL resultante. La salida
correcta es un puerto propio:

```csharp
// Application/Common/Interfaces/ICoOccurrenceQuery.cs   ← el hueco, en Application
public interface ICoOccurrenceQuery
{
    /// <summary>Conceptos que suelen aparecer junto a los de la lista.</summary>
    Task<IReadOnlyList<Recommendation>> GetRecommendationsAsync(
        IReadOnlyCollection<int> itemIds, int limit, CancellationToken ct);
}

// Infrastructure/Persistence/Queries/CoOccurrenceQuery.cs  ← el relleno, en Infrastructure
internal sealed class CoOccurrenceQuery(AppDbContext db) : ICoOccurrenceQuery
{
    public async Task<IReadOnlyList<Recommendation>> GetRecommendationsAsync(...)
        => await db.Database.SqlQuery<Recommendation>($"...").ToListAsync(ct);
}
```

El manejador inyecta `ICoOccurrenceQuery` y sigue siendo verificable sin base de datos. El SQL crudo
queda encerrado en `Infrastructure`, que es su sitio.

**Caso 2: transacción sobre varios `SaveChangesAsync`.** `IAppDbContext` no expone
`Database.BeginTransactionAsync()`, y es deliberado: si `Application` pudiera abrir transacciones,
estaría gestionando un detalle de persistencia.

Si aparece la necesidad —CU-05, borrado de cuenta, es el candidato: hay que borrar de varias tablas
respetando RN-70— hay dos salidas legítimas, y **la primera es casi siempre la buena**:

1. **Hacerlo en un solo `SaveChangesAsync`.** EF Core ya lo envuelve en una transacción implícita.
   Si todos los cambios caben en una llamada, no necesitas nada más.
2. Si de verdad no cabe, declarar un puerto explícito (`IUnitOfWork` con `ExecuteInTransactionAsync`)
   e implementarlo en `Infrastructure`. Pero por **EC-10.2** (ninguna abstracción sin dos usos
   reales), no lo crees hasta tener el segundo caso delante.

---

## Los cinco errores que vas a cometer con `IAppDbContext`

| # | Error | Síntoma | Arreglo |
|---|---|---|---|
| 1 | Olvidar `SaveChangesAsync` | El endpoint devuelve 200 y no se guarda nada | Llamarlo; y en el test de integración, comprobar que la fila existe |
| 2 | `AsNoTracking` en una consulta que luego modificas | Modificas la entidad y `SaveChangesAsync` no emite nada. Sin error | Quitar el `AsNoTracking` cuando vayas a escribir |
| 3 | `ToListAsync` a mitad de la cadena | Lento al principio, sin memoria después | Que el `...Async` sea siempre la **última** operación |
| 4 | Consulta dentro de un `foreach` (problema N+1) | Una consulta por elemento | `Include`, o `Select` con proyección, o una consulta con `WHERE ... IN` |
| 5 | Pasar el `DbContext` a un singleton | `ObjectDisposedException` aleatorias | `IServiceScopeFactory` y un ámbito por vuelta (ver `02-inyeccion-y-pipeline.md` §A.3) |

---

# Parte 5 — Autocomprobación

**1. Un compañero escribe el manejador de CU-08 (edición de un plano) así, y el autoguardado no
guarda nada. ¿Por qué?**

```csharp
var layout = await db.Layouts.AsNoTracking()
    .FirstOrDefaultAsync(l => l.LayoutId == cmd.LayoutId, ct);
layout!.Cells = cmd.Cells;
await db.SaveChangesAsync(ct);
```

<details><summary>Respuesta</summary>

Por el `AsNoTracking()`. Sin seguimiento, el contexto no guarda la copia de referencia con la que
compara al llamar a `SaveChangesAsync`, así que no detecta ningún cambio y no emite ningún `UPDATE`.
Devuelve `0` y no lanza nada: es un fallo completamente silencioso.

Se arregla quitando el `AsNoTracking()`. Es error nº 2 de la tabla, y en el patrón «ID First» del
editor duele especialmente: el autoguardado parecería funcionar y el trabajo del usuario se perdería
al recargar.
</details>

**2. ¿Por qué el canje del token de refresco usa `ExecuteUpdateAsync` en vez del patrón normal, si el
resto de los manejadores no lo hacen?**

<details><summary>Respuesta</summary>

Porque RN-20.4 exige atomicidad explícitamente, y el patrón normal no la da. Leer la fila, comprobar
`used_at == null` y guardar son **dos viajes**; entre ellos, otra petición concurrente puede leer la
misma fila con `used_at` todavía a NULL. Las dos emitirían sucesor y tendrías dos cadenas divergentes
en la misma familia.

`ExecuteUpdateAsync` con `WHERE used_at IS NULL` es una única sentencia que PostgreSQL ejecuta de
forma atómica, y su valor de retorno —el número de filas afectadas— es la respuesta a «¿gané la
carrera?». Devuelve 1 para la ganadora y 0 para la perdedora.

No se usa en todas partes porque salta el *change tracker*, se ejecuta fuera de la transacción de
`SaveChangesAsync` y no dispara interceptores. Es la herramienta correcta para la atomicidad
condicionada y las actualizaciones masivas, no el patrón por defecto.
</details>

**3. `AppDbContext` expone dieciocho `DbSet` e `IAppDbContext` tres. Al implementar CU-07 (creación
de un plano), ¿añades a la interfaz solo `Layouts`, o los cinco de planos de una vez?**

<details><summary>Respuesta</summary>

Solo los que CU-07 use de verdad. Es **EC-10.2** y **EC-80.5** (entregar el mínimo que cumple el
requisito): la interfaz crece empujada por necesidades reales, no por simetría con la clase que la
implementa.

Añadir `PoiLayouts` «porque hará falta en CU-10» tiene un coste concreto: cada `DbSet` de
`IAppDbContext` es superficie que un doble de prueba tiene que implementar en los tests. Una interfaz
con dieciocho `DbSet` es una interfaz que nadie puede falsear cómodamente, y entonces deja de
cumplir el propósito para el que existe.
</details>

**4. Estás implementando CU-16 (listado de planos de un POI) y necesitas devolver, por cada plano, su
nombre, su número de upvotes y el correo del autor. ¿`IAppDbContext` o `Persistence/Queries/`?**

<details><summary>Respuesta</summary>

**`IAppDbContext`, salvo que se demuestre lo contrario.** Es un `JOIN` con un `COUNT` agrupado, y LINQ
lo expresa con claridad:

```csharp
await db.PoiLayouts
    .AsNoTracking()
    .Where(pl => pl.PoiId == poiId)
    .Select(pl => new LayoutSummary(
        pl.Layout.LayoutId,
        pl.Layout.Name,
        pl.Layout.Author.Email,
        pl.Upvotes.Count()))          // se traduce a un COUNT correlacionado
    .OrderByDescending(x => x.Upvotes)
    .ToListAsync(ct);
```

`Persistence/Queries/` se reserva para lo que LINQ expresa mal o para lo que necesita SQL específico
de PostgreSQL —el `gin_trgm_ops` del autocompletado, la autounión del recomendador—. Sacar esta a una
consulta propia sería abstracción prematura, y la regla 4 de organización de `file_structure.md` lo
dice: consultas específicas *«solo donde exista complejidad real»*.

El matiz honesto: si al medirlo el SQL generado resulta ser un N+1 o un plan malo, entonces sí — pero
esa decisión se toma con el plan de ejecución delante, no por adelantado.
</details>

**5. ¿Por qué `LoginUserHandler` recibe `TimeProvider` en vez de llamar a `DateTimeOffset.UtcNow`, y
por qué `RegisterUserHandler` no lo recibe?**

<details><summary>Respuesta</summary>

Porque `DateTimeOffset.UtcNow` es una dependencia oculta y no controlable. Con `TimeProvider`
inyectado, un test puede usar un `FakeTimeProvider`, adelantar el reloj y verificar los plazos de
RN-20.3 —los 15 minutos del token de acceso, los 7 días del de refresco, los 30 del tope absoluto—
sin esperar el tiempo real.

Y no lo recibe el del registro porque **no tiene ninguna fecha que escribir**: la tabla `users` son
cinco columnas y ninguna es un `timestamp`. Inyectar el reloj «por coherencia con los demás
manejadores» sería una dependencia que no se usa. La lista de dependencias de un manejador se lee
como el inventario de lo que ese caso de uso toca de verdad; en cuanto lleva cosas de adorno, deja
de informar.

Es la misma lógica que EC-40.5 aplicada al reloj: el tiempo es una dependencia externa, y las
dependencias externas entran como interfaz. `TimeProvider` es la interfaz que .NET 8 estandarizó para
esto, así que no hay que inventar un `IClock` propio.

Y no es teórico: EC-60.1 obliga a probar las reglas `RN-NN` implementadas en `Domain`, y RN-20.3 y
RN-20.4 son reglas con fechas. Sin reloj inyectable no hay forma razonable de escribir esos tests.
</details>

**6. `UserRules` está en `Domain` y CU-01 invoca la decena RN-10 entera. ¿Por qué `UserRules` no
implementa RN-10.1 ni RN-10.2, si son reglas de usuario y CU-01 las necesita?**

<details><summary>Respuesta</summary>

Porque las dos son reglas de **unicidad**, y responder «¿existe ya este correo?» exige consultar la
tabla `users`. `Tfg.Domain` no referencia EF Core (EC-40.1), así que no puede hacerlo aunque
quisiera.

El criterio no es «¿de qué habla la regla?» sino «¿qué necesita para decidir?». RN-10.3 decide
mirando una cadena, y por eso cabe en `Domain`, es estática, no tiene dependencias y se prueba con
tres líneas de xUnit. RN-10.1 y RN-10.2 necesitan el estado del sistema, así que viven en el
manejador de `Application`, que sí tiene `IAppDbContext`.

Fíjate en la consecuencia práctica: EC-60.1 obliga a probar «las reglas `RN-NN` implementadas en
`Domain`». Ese reparto es exactamente el que decide qué acaba teniendo test obligatorio.
</details>

**7. Un manejador de `Application` detecta que el correo ya está registrado. Lanza
`DomainException`. ¿Qué habría pasado si el proyecto hubiese elegido devolver un `Result<T>` y el
autor del controlador se olvidara de mirar `result.IsSuccess`?**

<details><summary>Respuesta</summary>

El controlador devolvería **200 con un cuerpo vacío o basura**, y nadie se enteraría. El usuario
vería la pantalla de «bienvenido» y no habría ninguna fila en `users`. Ni un log, ni una alerta, ni
una traza: un fallo silencioso de los que se descubren semanas después.

Con la excepción, olvidarse no es una opción: si nadie la captura, sube hasta `AppExceptionHandler`,
que la traduce a `ProblemDetails` con su código, y si fuese una excepción imprevista saldría un 500
**registrado en el log**. Ese es el argumento entero de EC-50.5: no es que las excepciones sean más
elegantes, es que **el modo de fallar al olvidarse es mucho peor con `Result`**.

El coste que uno esperaría —lanzar excepciones es caro— resulta irrelevante aquí: 10-50 µs frente a
los ~50 ms que Argon2id gasta en cada registro por RN-SEG-01.

Y el reverso, que es la otra mitad de EC-50.5: una primitiva que falla de forma normal —parsear una
cadena PHC, validar un plano— **sí** devuelve su fallo (`TryParse`, `LayoutValidationResult`),
porque ahí el llamante tiene que inspeccionar el dato, no propagarlo.
</details>
