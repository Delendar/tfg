# 02 — Inyección de dependencias y pipeline

> Ficheros explicados: la fase 1 de `Backend/src/Tfg.Api/Program.cs` y
> `Backend/src/Tfg.Infrastructure/DependencyInjection.cs`.
> Prerrequisito: `01-program-cs.md`, sobre todo la sección de las dos fases.

Este documento tiene dos mitades que se corresponden con las dos fases del arranque:

- **Parte A — el contenedor** (todo lo anterior a `builder.Build()`): quién construye tus objetos.
- **Parte B — la pipeline** (todo lo posterior): qué le pasa a cada petición.

---

# Parte A — La inyección de dependencias

## A.1 El problema que resuelve

Imagina el manejador de CU-02 (inicio de sesión) escrito sin inyección de dependencias:

```csharp
// ❌ Cómo NO se hace
public class LoginUserHandler
{
    public async Task<LoginResult> HandleAsync(LoginCommand command)
    {
        var db = new AppDbContext(/* ¿de dónde saco las opciones? */);
        var hasher = new Argon2PasswordHasher();
        var tokens = new JwtTokenService(/* ¿de dónde saco el secreto? */);
        ...
    }
}
```

Cuatro problemas, en orden creciente de gravedad:

1. **El manejador tiene que saber construir cosas que no le importan.** Para hacer login necesita
   saber la cadena de conexión de PostgreSQL. Eso no es asunto suyo.
2. **Se rompe la regla de dependencias de la arquitectura.** `LoginUserHandler` vive en
   `Tfg.Application`; `AppDbContext` vive en `Tfg.Infrastructure`. Escribir `new AppDbContext(...)`
   obliga a que `Application` referencie a `Infrastructure`, invirtiendo la flecha
   `Infrastructure → Application` que define toda la Clean Architecture del proyecto.
3. **No se puede probar.** Para verificar «una contraseña incorrecta devuelve `ERROR_LOGIN_FAILED`»
   necesitarías una base de datos PostgreSQL levantada. Un test unitario de una regla de negocio
   no debería necesitar red.
4. **No se puede cambiar la implementación.** Si mañana Argon2 se sustituye por otro algoritmo, hay
   que buscar todos los `new Argon2PasswordHasher()` del código.

La inyección de dependencias da la vuelta al problema. El manejador **declara lo que necesita** y
alguien de fuera se lo entrega:

```csharp
// ✅ Cómo sí
public class LoginUserHandler(
    IAppDbContext db,
    IPasswordHasher hasher,
    ITokenService tokens)
{
    public async Task<LoginResult> HandleAsync(LoginCommand command, CancellationToken ct)
    {
        // db, hasher y tokens ya están aquí. No sé quién los construyó ni me importa.
    }
}
```

Esa sintaxis —parámetros pegados al nombre de la clase— es un **constructor primario** de C# 12. Es
azúcar sintáctico: el compilador genera el constructor y los campos privados por ti. Es el estilo que
ya usa `AppDbContext` en este repositorio (`public class AppDbContext(DbContextOptions<AppDbContext> options)`).

Fíjate en que los tres parámetros son **interfaces**, y en que las tres viven en
`Tfg.Application/Common/Interfaces/`. Eso es exactamente **EC-40.5**: *toda dependencia externa entra
como interfaz en `Application/Common/Interfaces/`*. `Application` define el hueco (el **puerto**);
`Infrastructure` lo rellena (el **adaptador**). El manejador es verificable sin base de datos porque
en el test le pasas un doble de prueba que implementa `IAppDbContext`.

> **La idea en una frase**
> Una clase nunca busca sus dependencias: las recibe. Quien las busca es el contenedor, y el
> contenedor solo se configura en un sitio.

---

## A.2 `builder.Services` es una lista de recetas, no de objetos

`builder.Services` es un `IServiceCollection`, que a efectos prácticos es una **lista de recetas**.
Cada `Add...` añade una entrada con tres datos:

```text
┌──────────────────────┬────────────────────────────┬───────────┐
│ Tipo de servicio     │ Cómo se fabrica            │ Vida útil │
│ (lo que se pide)     │ (implementación o fábrica) │           │
├──────────────────────┼────────────────────────────┼───────────┤
│ IPasswordHasher      │ new Argon2PasswordHasher() │ Singleton │
│ AppDbContext         │ new AppDbContext(options)  │ Scoped    │
│ IAppDbContext        │ sp => sp.Get<AppDbContext>()│ Scoped    │
└──────────────────────┴────────────────────────────┴───────────┘
```

Insisto en el punto de `01`, porque es el malentendido más frecuente: **añadir una receta no cocina
nada**. Al terminar la fase 1 no existe ni un solo `Argon2PasswordHasher` en memoria. Existe una
lista que dice cómo fabricarlo si hace falta.

### Cómo resuelve el contenedor

Cuando llega una petición a `POST /api/auth/login`, ASP.NET Core necesita un `AuthController`. El
proceso es recursivo:

```text
Necesito AuthController
  └─ su constructor pide LoginUserHandler
       ├─ su constructor pide IAppDbContext  → receta → AppDbContext → pide DbContextOptions → ✓
       ├─ su constructor pide IPasswordHasher → receta → Argon2PasswordHasher → sin dependencias ✓
       └─ su constructor pide ITokenService   → receta → JwtTokenService → pide IOptions<Jwt> → ✓
```

Esto se llama **grafo de dependencias**, y el contenedor lo recorre de abajo arriba en cada petición.
Si falta una receta a mitad del recorrido, obtienes:

```text
InvalidOperationException: Unable to resolve service for type
'Tfg.Application.Common.Interfaces.ITokenService' while attempting to
activate 'Tfg.Application.Users.LoginUser.LoginUserHandler'.
```

Ese mensaje se lee del revés: *«al construir `LoginUserHandler` me pidió `ITokenService` y no
tengo receta»*. Traducción práctica: **te ha faltado un `Add...` en `AddInfrastructure`**. Es, con
diferencia, el error de arranque más común que te vas a encontrar en este proyecto.

> **Buena noticia**
> En Development, `WebApplication.CreateBuilder` activa `ValidateOnBuild`, así que el contenedor
> intenta resolver todo el grafo en el propio `builder.Build()` y falla **al arrancar**, no en la
> primera petición. Un fallo al arrancar es infinitamente mejor que uno en producción a las tres
> semanas.

---

## A.3 Los tres ciclos de vida

Es la decisión que más se equivoca y la que peores síntomas produce. Los tres:

| Método | Cuántas instancias | Cuándo usarlo |
|---|---|---|
| `AddSingleton` | **Una** para todo el proceso, desde el primer uso hasta el apagado | El objeto no tiene estado mutable por petición, o es caro de crear y seguro de compartir |
| `AddScoped` | **Una por ámbito**, y en una API web un ámbito = una petición HTTP | El objeto acumula estado que pertenece a esa petición |
| `AddTransient` | **Una nueva en cada inyección** | Objetos ligeros y sin estado; en la práctica, el menos usado |

### Los dos casos reales del repositorio

```csharp
services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
```

**Singleton, y con razón.** Un hasher de contraseñas es una función pura disfrazada de objeto: le das
una contraseña, te devuelve un hash. No guarda nada entre llamadas, así que dos peticiones
simultáneas usando la misma instancia no pueden interferir. Y Argon2 se configura con parámetros de
coste (memoria, iteraciones, paralelismo) que conviene fijar una vez.

```csharp
services.AddDbContext<AppDbContext>(...);   // ← Scoped, aunque no lo diga
```

**Scoped**, y es el ciclo de vida por defecto de `AddDbContext` — no hay que pedirlo. La razón está
en qué **es** un `DbContext`: no es «una conexión a la base de datos», es una **unidad de trabajo**.
Lleva un registro de qué entidades ha leído y cuáles has modificado (el *change tracker*), de modo que
al llamar a `SaveChangesAsync()` sabe qué `UPDATE` emitir. Ese registro es estado, y ese estado
pertenece a la petición que lo generó.

Piensa qué pasaría si fuera singleton: la petición A carga un usuario y lo modifica, la petición B
llama a `SaveChangesAsync()`... y guarda los cambios de A. Además, un `DbContext` **no es seguro
para uso concurrente**: dos peticiones simultáneas provocan la excepción *«A second operation was
started on this context instance before a previous operation completed»*.

> **Y sin embargo, ¿no es carísimo crear un `DbContext` por petición?**
> No. `DbContext` es deliberadamente barato: el modelo (todas las configuraciones de
> `Persistence/Configurations/`) se construye **una sola vez** y se cachea en un singleton interno
> que EF Core gestiona por ti. Y la conexión TCP a PostgreSQL sale de un *pool* que mantiene Npgsql,
> no se abre de cero. Lo único que se crea por petición es un objeto pequeño con un diccionario vacío.

### La dependencia cautiva

Este es el fallo clásico que produce el ciclo de vida mal elegido:

```csharp
// ❌ Dependencia cautiva
public class MiServicio(IAppDbContext db) { ... }
services.AddSingleton<MiServicio>();          // singleton que captura un scoped
```

El singleton se construye **una vez**, y en ese momento se queda con **el `DbContext` de la primera
petición** para siempre. Esa petición termina, su ámbito se destruye, el `DbContext` se desecha... y
el singleton sigue agarrado a un objeto muerto. El síntoma llega mucho después y es desconcertante:
`ObjectDisposedException` en peticiones aleatorias.

La regla mnemotécnica: **un servicio nunca puede depender de otro de vida más corta**.

```text
Singleton  ──puede depender de──▶  Singleton                  ✅
Scoped     ──puede depender de──▶  Singleton, Scoped          ✅
Transient  ──puede depender de──▶  cualquiera                 ✅
Singleton  ──depende de──▶  Scoped                            ❌ cautiva
```

En Development .NET te protege: `ValidateScopes` está activo y el arranque falla con *«Cannot consume
scoped service X from singleton Y»*. **Esto va a importarte de verdad en el scraping**: el
`PriceScrapingService` será un `BackgroundService`, y los `BackgroundService` se registran como
singleton. No puede inyectar `IAppDbContext` en su constructor. Tiene que inyectar
`IServiceScopeFactory` y abrir un ámbito por vuelta del temporizador — el mismo patrón que ya viste
en el seeder de `Program.cs`.

---

## A.4 `DependencyInjection.cs` diseccionado

```csharp
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    { ... }
}
```

**Por qué es un método de extensión.** El `this` del primer parámetro convierte el método en algo que
se llama como si fuera propio de `IServiceCollection`: `builder.Services.AddInfrastructure(...)`. Es
la misma técnica que usan `AddControllers()` y `AddProblemDetails()`, y aquí sirve a un propósito
arquitectónico concreto: **`Program.cs` no necesita conocer ni un solo tipo concreto de
infraestructura**. La palabra `AppDbContext` no aparece en ningún registro de `Program.cs`.

Esto tiene un nombre: **composition root** (raíz de composición). El principio es que el conocimiento
de qué implementación concreta cumple cada interfaz esté concentrado en **un único punto del programa,
lo más cerca posible del arranque**. Si mañana cambias PostgreSQL por SQL Server, tocas este fichero
y solo este fichero.

**Por qué devuelve `IServiceCollection`.** Para permitir encadenar:
`builder.Services.AddInfrastructure(config).AddOtraCosa()`. Es una convención de la biblioteca
estándar; sigue el mismo patrón por consistencia.

### La guarda de la cadena de conexión

```csharp
var connectionString = configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Falta la cadena de conexión 'ConnectionStrings:DefaultConnection'. "
        + "En desarrollo se define con 'dotnet user-secrets set'.");
}
```

Esto es **EC-50.4** (guarda al principio del método, siempre con llaves) y es un ejemplo de *fallo
rápido*. Sin esta guarda, la ausencia de la cadena no daría error aquí: daría un error críptico de
Npgsql en la primera petición que tocase la base de datos, media hora después y en otro sitio.

Y observa el mensaje: no dice «error de configuración», dice **qué falta y cómo se arregla**. Un
mensaje de excepción es documentación que se lee justo en el momento en que hace falta.

> **Matiz sobre EC-50.5**
> La regla dice que *los fallos esperados se devuelven, no se lanzan*. ¿No la contradice este
> `throw`? No: una configuración ausente **no es un fallo esperado**, es un error de despliegue. La
> aplicación no puede funcionar de ninguna manera, y lo correcto es que no arranque. EC-50.5 habla de
> cosas como una contraseña que no coincide, que ocurren a diario en el funcionamiento normal.

### El registro del `DbContext`

```csharp
services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(connectionString, npgsql => npgsql
        .ConfigureDataSource(dataSource => dataSource.EnableDynamicJson()))
    .UseSnakeCaseNamingConvention());
```

Cuatro capas anidadas. De fuera adentro:

1. **`AddDbContext<AppDbContext>`** — registra el contexto como *scoped* y, además, registra
   `DbContextOptions<AppDbContext>` para que el constructor primario del contexto pueda recibirlo.
2. **`UseNpgsql(connectionString, ...)`** — elige el proveedor de base de datos. Aquí es donde EF Core
   deja de ser genérico y empieza a hablar PostgreSQL.
3. **`ConfigureDataSource(... EnableDynamicJson())`** — el detalle que el comentario del código
   explica: Npgsql 9 exige *opt-in* explícito para serializar tipos arbitrarios a `jsonb`. Sin esta
   línea, el `Dictionary<string, string>` de los atributos de producto lanza `NotSupportedException`
   al guardar. Es exactamente el tipo de comentario que pide **EC-30.2**: explica el *porqué*, no
   parafrasea la línea.
4. **`UseSnakeCaseNamingConvention()`** — de `EFCore.NamingConventions`. Traduce automáticamente
   `PascalCase` a `snake_case`: la propiedad `AbsoluteExpiresAt` de `Session` se convierte en la
   columna `absolute_expires_at` sin que nadie escriba un solo `HasColumnName`. Es lo que hace viable
   la convención de nomenclatura de BBDD del proyecto (**EC-20.12**).

### La línea más sutil del fichero

```csharp
services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
```

Se lee: *«cuando alguien pida un `IAppDbContext`, dale el `AppDbContext` que ya existe en este
ámbito»*. Se llama **registro de reenvío** (*forwarding registration*), y aquí está el motivo de que
no se escriba de la forma obvia:

```csharp
// ❌ Parece equivalente. No lo es.
services.AddScoped<IAppDbContext, AppDbContext>();
```

Con esa versión tendrías **dos recetas distintas** que fabrican `AppDbContext`: la de `AddDbContext`
(para quien pida `AppDbContext`) y esta (para quien pida `IAppDbContext`). El contenedor las trata
como servicios independientes, así que en una misma petición se crearían **dos instancias** con dos
*change trackers* separados. El síntoma sería precioso y desesperante: modificas una entidad a través
de `IAppDbContext`, llamas a `SaveChangesAsync()` en el `AppDbContext`, y no se guarda nada. Sin
error, sin excepción. Simplemente no pasa nada.

La versión con lambda garantiza **una sola instancia por petición**, vista por dos nombres distintos.

Y la lambda recibe `sp`, el `IServiceProvider` del ámbito actual — no el raíz. Por eso funciona:
resuelve el `AppDbContext` *de esta petición*.

### Lo que le falta a este fichero

Hoy `AddInfrastructure` registra tres cosas. Cuando el sistema esté completo tendrá que registrar
también los adaptadores de los puertos de `Application`: `ITokenService`, `IPlaceLookup`,
`IRecipeSuggester`, `IPriceScraper`, y el `BackgroundService` del scraping. El mockup
`03-Program.futuro.cs` los enumera todos con su ciclo de vida razonado.

---

## A.5 El patrón de opciones, que vas a necesitar pronto

Cuando implementes CU-02 necesitarás leer `Jwt:Secret`, `Jwt:AccessTokenMinutes` y
`Jwt:RefreshTokenDays`. La forma ingenua es inyectar `IConfiguration` en el servicio y leer las
claves ahí. La forma correcta es el **patrón de opciones**: una clase POCO fuertemente tipada.

```csharp
// En Tfg.Infrastructure/Identity/JwtOptions.cs
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;   // RN-20.3
    public int RefreshTokenDays { get; set; } = 7;      // RN-20.3
}

// En AddInfrastructure
services.AddOptions<JwtOptions>()
    .Bind(configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();      // ← si falta el secreto, no arranca

// En quien lo consume
public class JwtTokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _jwt = options.Value;
}
```

Tres ventajas sobre inyectar `IConfiguration`:

1. **Tipado.** `_jwt.AccessTokenMinutes` es un `int`, no un `configuration["Jwt:AccessTokenMinutes"]`
   que devuelve `string?` y hay que parsear a mano en cada uso.
2. **`ValidateOnStart()`.** Mismo principio que la guarda de la cadena de conexión: si el secreto
   falta, la aplicación no arranca. Sin esto, el fallo aparecería en el primer login.
3. **Testabilidad.** En un test construyes `Options.Create(new JwtOptions { ... })` y ya está; no
   necesitas montar un `IConfiguration` falso.

Nota sobre las variantes: `IOptions<T>` se resuelve una vez y no cambia (es lo que quieres para el
JWT). Existen también `IOptionsSnapshot<T>`, que relee por ámbito, y `IOptionsMonitor<T>`, que
notifica cambios en caliente. Para este proyecto, `IOptions<T>` basta en todos los casos.

---

# Parte B — La pipeline de middleware

## B.1 El modelo de la cebolla

Un **middleware** es una pieza que se coloca en el camino de cada petición HTTP. La pipeline es la
cadena de todas ellas, y su forma no es una fila: es una **cebolla**. Cada middleware envuelve a
todos los que se registran después de él.

```text
   PETICIÓN                                                    RESPUESTA
      │                                                            ▲
      ▼                                                            │
 ┌────────────────────────────────────────────────────────────────────┐
 │ UseExceptionHandler                                                │
 │  ┌──────────────────────────────────────────────────────────────┐  │
 │  │ UseStatusCodePages                                           │  │
 │  │  ┌────────────────────────────────────────────────────────┐  │  │
 │  │  │ UseHttpsRedirection                                    │  │  │
 │  │  │  ┌──────────────────────────────────────────────────┐  │  │  │
 │  │  │  │ UseAuthentication   ← ¿quién eres?                │  │  │  │
 │  │  │  │  ┌────────────────────────────────────────────┐  │  │  │  │
 │  │  │  │  │ UseAuthorization  ← ¿puedes?               │  │  │  │  │
 │  │  │  │  │  ┌──────────────────────────────────────┐  │  │  │  │  │
 │  │  │  │  │  │  MapControllers  ← TERMINAL          │  │  │  │  │  │
 │  │  │  │  │  │  Aquí se ejecuta tu AuthController   │  │  │  │  │  │
 │  │  │  │  │  └──────────────────────────────────────┘  │  │  │  │  │
 │  │  │  │  └────────────────────────────────────────────┘  │  │  │  │
 │  │  │  └──────────────────────────────────────────────────┘  │  │  │
 │  │  └────────────────────────────────────────────────────────┘  │  │
 │  └──────────────────────────────────────────────────────────────┘  │
 └────────────────────────────────────────────────────────────────────┘
```

Consecuencias directas de esta forma, y las tres explican decisiones del `Program.cs` real:

- **Cada middleware se ejecuta dos veces por petición**: una a la ida, otra a la vuelta.
- **Un middleware solo puede proteger o modificar lo que está dentro de él.** Por eso el manejador de
  excepciones va el primero: es la única posición desde la que envuelve a todos.
- **Un middleware puede cortocircuitar**: responder él mismo y no llamar a los de dentro. Es
  exactamente lo que hace `UseAuthorization()` al devolver un 401.

## B.2 Qué es un middleware por dentro

Despojado de ceremonia, es una función que recibe el contexto y «el resto de la cebolla»:

```csharp
app.Use(async (context, next) =>
{
    // ── IDA: antes de que se ejecute nada de dentro ──
    var inicio = Stopwatch.GetTimestamp();

    await next(context);      // ⚡ entra en la capa siguiente y espera a que vuelva

    // ── VUELTA: los de dentro ya han terminado ──
    var ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
    logger.LogInformation("{Ruta} tardó {Ms} ms", context.Request.Path, ms);
});
```

`await next(context)` es toda la magia. Es la llamada al middleware siguiente, y no vuelve hasta que
**toda** la cebolla interior ha terminado.

Dos reglas que cuestan un rato de depuración si no se saben:

> **El error típico nº1: olvidar `await next(context)`**
> Si no lo llamas, cortas la petición ahí mismo. Si además no escribes ninguna respuesta, el cliente
> recibe un 200 con cuerpo vacío. No hay error, no hay traza, no hay nada. Solo silencio.

> **El error típico nº2: tocar las cabeceras después de `await next(context)`**
> `context.Response.Headers["X-Algo"] = "valor"` después del `await` lanza
> `InvalidOperationException: Headers are read-only, response has already started`. HTTP manda las
> cabeceras antes que el cuerpo; si un middleware interior ya empezó a escribir el cuerpo, el barco
> ha zarpado. **Las cabeceras se ponen en la ida, no en la vuelta.** (Si de verdad necesitas
> decidirlo tarde, existe `context.Response.OnStarting(...)`, que registra una devolución de llamada
> que se ejecuta justo antes del envío.)

### `Use`, `Run` y `Map`

| Método | Qué hace |
|---|---|
| `app.Use(...)` | Middleware normal: puede llamar a `next` o cortocircuitar |
| `app.Run(...)` | Middleware **terminal**: nunca llama a `next`. Es el final de la cebolla |
| `app.Map(...)` | Bifurca la pipeline según el prefijo de la ruta |
| `app.MapControllers()` | Registra los endpoints en el sistema de enrutado. En la práctica actúa como terminal |

Ojo con la colisión de nombres: `app.Run(async ctx => ...)` (middleware terminal) **no es lo mismo**
que `app.Run()` sin argumentos (arrancar el servidor). Son dos métodos distintos que comparten
nombre. En `Program.cs` aparece el segundo.

## B.3 Por qué el orden es diseño, no gusto

Cuatro reglas de orden, todas deducibles de la cebolla:

**1. El manejador de excepciones va el primero.** Solo protege lo que queda dentro. Es la razón de
que `app.UseExceptionHandler()` sea la primera línea de la fase 2.

**2. `UseAuthentication()` antes que `UseAuthorization()`.** El primero rellena `HttpContext.User`; el
segundo lo consulta. Invertirlos —o, como está hoy el fichero, poner solo el segundo— hace que
`HttpContext.User` esté siempre vacío y **todo `[Authorize]` devuelva 401 sin excepción**. Es un fallo
silencioso: compila, arranca y funciona, hasta que añades el primer endpoint protegido.

**3. `UseCors()` antes que autenticación y autorización.** Cuando el frontend en `localhost:5173`
llame a la API en `localhost:5058`, el navegador enviará primero una petición `OPTIONS` de
comprobación previa (*preflight*). Esa petición **no lleva la cabecera `Authorization`** — el
navegador no la incluye por diseño. Si CORS está detrás de la autorización, el *preflight* se topa con
un 401, el navegador concluye que la API no permite el origen, y ves en la consola un error de CORS
que en realidad es un problema de orden de middleware. Este es un clásico y te va a pasar; recuérdalo
cuando ocurra.

**4. Enrutado y endpoints al final.** Son el destino, no el tránsito.

### El orden completo previsto para este proyecto

```text
 1. UseExceptionHandler        ← lo envuelve todo
 2. UseStatusCodePages         ← pone cuerpo a los errores sin cuerpo
 3. UseHttpsRedirection
 4. UseStaticFiles             ← la SPA: barato y sin auth, cuanto antes mejor
 5. UseCors                    ← ANTES de auth, por el preflight
 6. UseRateLimiter             ← proteger el login de fuerza bruta (RN-SEG-01)
 7. UseAuthentication          ← ¿quién eres?  (valida el JWT)
 8. UseAuthorization           ← ¿puedes?      (lee los [Authorize])
 9. MapControllers             ← los endpoints
10. MapFallbackToFile          ← la SPA, DESPUÉS de los controladores
```

El detalle del punto 4: servir un fichero estático no requiere saber quién eres, así que colocarlo
antes de la autenticación evita hacer trabajo criptográfico inútil por cada `.js` y cada `.css` que
pide el navegador.

## B.4 ¿Cuándo escribir middleware propio?

Tu pregunta era si haría falta un middleware para validar los JWT. La respuesta completa:

**No lo escribas tú.** Lo hace `UseAuthentication()` con el esquema *JWT Bearer*, que verifica firma,
emisor, audiencia y caducidad con `Microsoft.AspNetCore.Authentication.JwtBearer` —paquete que ya
está en `Tfg.Api.csproj`—. Reimplementar la validación de firmas a mano es superficie de ataque
gratis: los fallos históricos de esta familia (aceptar `alg: none`, no comparar en tiempo constante,
confundir HMAC con RSA) están todos ya cerrados en la implementación oficial.

**Middleware propio que sí tiene sentido en este proyecto:**

| Pieza | Para qué | Prioridad |
|---|---|---|
| `RequestIdMiddleware` | Genera un identificador por petición y lo mete en el ámbito de trazas. Cuando algo falle en producción tendrás un identificador que correlaciona todas las líneas de log de esa petición, y puedes devolverlo en el `ProblemDetails` para que el usuario te lo diga | Alta, y es barato |
| `AppExceptionHandler` (`IExceptionHandler`) | Traducir las excepciones propias del dominio a `ProblemDetails` con el estado HTTP correcto | Media |

Sobre el segundo hay un matiz que conviene aclarar, porque `file_structure.md` lo llama
«`Middleware/ExceptionHandlingMiddleware.cs`». Desde .NET 8 existe una forma mejor que un middleware
para esto: implementar la interfaz `IExceptionHandler`.

```csharp
// Tfg.Api/Middleware/AppExceptionHandler.cs
internal sealed class AppExceptionHandler(IProblemDetailsService problemDetails)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        // Devolver false = "no sé tratar esta"; se la pasa al manejador por defecto.
        if (exception is not DomainException domain) { return false; }

        context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Title = domain.Code, Detail = domain.Message },
        });
    }
}

// En Program.cs, fase 1:
builder.Services.AddExceptionHandler<AppExceptionHandler>();
```

Se registra en la **fase 1** con `AddExceptionHandler<T>()` y se activa con el
`app.UseExceptionHandler()` que **ya está** en el fichero: no hace falta tocar la fase 2. Puedes
encadenar varios; se prueban en orden de registro hasta que uno devuelve `true`.

Y una observación que ata esto con la arquitectura: por **EC-50.5** los fallos esperados se
*devuelven*, no se lanzan. Un login con contraseña incorrecta no lanzará una excepción — el manejador
devolverá un resultado y el controlador lo traducirá a un 401. Así que este manejador de excepciones
verá mucho menos tráfico del que parece: es la red de seguridad para lo genuinamente inesperado, no
la vía normal de reportar errores de negocio.

---

## B.5 Autocomprobación

**1. ¿Por qué `services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>())` y no
`services.AddScoped<IAppDbContext, AppDbContext>()`?**

<details><summary>Respuesta</summary>

Porque la segunda versión crea una receta *independiente* de la de `AddDbContext`, y el contenedor
fabricaría **dos instancias de `AppDbContext` por petición**, cada una con su propio *change tracker*.
Modificarías entidades en una y llamarías a `SaveChangesAsync()` en la otra: los cambios se perderían
silenciosamente, sin excepción ni traza. La lambda reenvía a la instancia que ya existe en el ámbito,
garantizando que hay exactamente una unidad de trabajo por petición.
</details>

**2. El `PriceScrapingService` será un `BackgroundService` y necesita leer y escribir en la base de
datos. ¿Puede inyectar `IAppDbContext` en su constructor?**

<details><summary>Respuesta</summary>

No. Los `BackgroundService` se registran como singleton, e inyectar un servicio *scoped* en un
singleton es una dependencia cautiva: se quedaría con el primer `DbContext` para siempre y acabaría
lanzando `ObjectDisposedException`. En Development ni siquiera arrancaría, porque `ValidateScopes`
lo detecta en el `builder.Build()`.

La solución es inyectar `IServiceScopeFactory` y abrir un ámbito en cada vuelta del temporizador:

```csharp
while (await timer.WaitForNextTickAsync(ct))
{
    using var scope = scopeFactory.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
    // ... una unidad de trabajo por vuelta, igual que una petición
}
```

Es el mismo patrón que el seeder de `Program.cs`, y por la misma razón: código que vive fuera del
ciclo de las peticiones tiene que fabricarse su propio ámbito.
</details>

**3. Escribes un middleware que añade la cabecera `X-Tiempo-Ms` con la duración de la petición.
Pones la cabecera después de `await next(context)`. ¿Funciona?**

<details><summary>Respuesta</summary>

No: lanza `InvalidOperationException: Headers are read-only, response has already started`. Al volver
del `await`, el controlador ya escribió el cuerpo de la respuesta, y en HTTP las cabeceras viajan
antes que el cuerpo. Solo funcionaría si nadie de dentro hubiese escrito nada todavía, lo cual no es
algo con lo que puedas contar.

La solución correcta es `context.Response.OnStarting(...)` en la ida: registra una devolución de
llamada que se ejecuta en el último instante antes de enviar las cabeceras, que es justo cuando aún
puedes modificarlas y ya conoces la duración.
</details>

**4. Un compañero pone `app.UseCors()` justo antes de `app.MapControllers()`, después de
`UseAuthorization()`. Todo funciona desde Postman, pero el frontend recibe errores de CORS en todas
las llamadas autenticadas. ¿Por qué?**

<details><summary>Respuesta</summary>

Por la petición de comprobación previa (*preflight*). Antes de una petición con cabeceras no
triviales —y `Authorization` lo es—, el navegador envía un `OPTIONS` que **deliberadamente no
incluye la cabecera `Authorization`**. Con CORS colocado detrás de `UseAuthorization()`, ese
`OPTIONS` llega a la autorización sin credenciales y recibe un 401 antes de que CORS llegue a
responder con las cabeceras `Access-Control-Allow-*`. El navegador ve una respuesta sin esas
cabeceras y aborta la petición real, reportándolo como error de CORS.

Postman no lo sufre porque no es un navegador: no hace *preflight* y no aplica la política del mismo
origen. De ahí que el síntoma sea «funciona en Postman, falla en el navegador», que es la firma
característica de este fallo.
</details>

---

**Siguiente:** `03-Program.futuro.cs` — el mismo fichero cuando estén todas las funcionalidades.
