// ═══════════════════════════════════════════════════════════════════════════════
//  MOCKUP — Program.cs con el sistema completo
// ═══════════════════════════════════════════════════════════════════════════════
//
//  ⚠️  ESTE FICHERO NO COMPILA Y NO FORMA PARTE DE NINGÚN PROYECTO.
//
//  Vive en apuntes/, fuera de Backend/, así que ningún .csproj lo recoge y
//  Directory.Build.props (TreatWarningsAsErrors) no lo toca. La mitad de los
//  tipos que menciona todavía no existen: son los que habrá que escribir.
//
//  Propósito: ver de un vistazo TODO lo que Program.cs tendrá que registrar y
//  en qué orden, para que ninguna decisión de arranque aparezca por sorpresa a
//  mitad de una funcionalidad.
//
//  Leyenda de los marcadores:
//    [HOY]      ya está en el Program.cs real del repositorio
//    [CU-NN]    lo exige ese caso de uso de docs/especificacion-funcional.md
//    [RN-NN.N]  lo exige esa regla de docs/logica-de-negocio.md
//    [SIN CU]   funcionalidad descrita en diseño-tfg.md que todavía no tiene
//               caso de uso escrito. NO implementar sin especificarla antes
//               (EC-80.2 y EC-70.3).
//
//  Documentos de referencia: 01-program-cs.md y 02-inyeccion-y-pipeline.md.
// ═══════════════════════════════════════════════════════════════════════════════

using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Tfg.Api.Middleware;
using Tfg.Application;
using Tfg.Infrastructure;
using Tfg.Infrastructure.Identity;
using Tfg.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ╔═══════════════════════════════════════════════════════════════════════════╗
// ║  FASE 1 — CONFIGURACIÓN DEL CONTENEDOR                                    ║
// ║                                                                           ║
// ║  Aquí solo se ANOTAN RECETAS. No se construye ningún objeto todavía.      ║
// ║  Todo lo de esta fase termina en builder.Build().                        ║
// ╚═══════════════════════════════════════════════════════════════════════════╝

// ───────────────────────────────────────────────────────────────────────────────
//  1. MVC, ERRORES Y DOCUMENTACIÓN
// ───────────────────────────────────────────────────────────────────────────────

// [HOY] Controladores con atributos, no Minimal APIs.
builder.Services.AddControllers(options =>
{
    // Ejemplo de filtro global: si en algún momento hiciera falta aplicar algo
    // a TODOS los controladores. Preferir atributos por acción mientras se
    // pueda; un filtro global es difícil de descubrir leyendo el controlador.
    // options.Filters.Add<MiFiltroGlobal>();
})
.ConfigureApiBehaviorOptions(options =>
{
    // [EC-50.1] Por defecto, [ApiController] ya convierte los errores de
    // validación del modelo en un ValidationProblemDetails 400. Se deja el
    // comportamiento estándar: es exactamente el formato que pide la regla.
    // options.SuppressModelStateInvalidFilter = false;  // ← el valor por defecto
});

// [HOY] [EC-50.1] Errores en formato ProblemDetails (RFC 7807).
builder.Services.AddProblemDetails(options =>
{
    // Enriquecer todos los ProblemDetails con el identificador de la petición,
    // para poder correlacionar lo que el usuario reporta con los logs.
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        context.ProblemDetails.Instance = context.HttpContext.Request.Path;
    };
});

// Traductor de las excepciones de dominio a ProblemDetails.
// Se registra aquí, en la fase 1; lo ACTIVA el app.UseExceptionHandler() de la
// fase 2, que ya está en el fichero real. Ver 02-inyeccion-y-pipeline.md §B.4.
// Se pueden encadenar varios: se prueban en orden hasta que uno devuelve true.
builder.Services.AddExceptionHandler<AppExceptionHandler>();

// [HOY] Generador de OpenAPI. Se REGISTRA siempre (es barato y mantiene el
// contenedor idéntico entre entornos); solo se EXPONE en Development.
builder.Services.AddOpenApi();

// ───────────────────────────────────────────────────────────────────────────────
//  2. OPCIONES FUERTEMENTE TIPADAS
//     Alternativa a leer IConfiguration["clave"] disperso por el código.
//     ValidateOnStart() = si falta configuración, la app NO ARRANCA.
// ───────────────────────────────────────────────────────────────────────────────

// [CU-02] [RN-20.3] Vidas de los tokens: 15 min el de acceso, 7 días el de
// refresco, 30 días el tope absoluto de la familia de sesión.
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// [SIN CU] Clave y cuota de la API de Google Maps (Place ID de los POIs).
builder.Services.AddOptions<GoogleMapsOptions>()
    .Bind(builder.Configuration.GetSection("GoogleMaps"))
    .ValidateOnStart();

// [SIN CU] Modelo y clave del proveedor de IA para la sugerencia de recetas.
builder.Services.AddOptions<AiOptions>()
    .Bind(builder.Configuration.GetSection("Ai"))
    .ValidateOnStart();

// [SIN CU] Cadencia del escaneo de precios y política de cortesía del scraping
// (retardo entre peticiones al mismo sitio, user-agent declarado, respeto a
// robots.txt). Estos valores son decisiones de diseño: han de quedar escritas
// en logica-de-negocio.md antes de implementarse.
builder.Services.AddOptions<ScrapingOptions>()
    .Bind(builder.Configuration.GetSection("Scraping"))
    .ValidateOnStart();

// ───────────────────────────────────────────────────────────────────────────────
//  3. AUTENTICACIÓN Y AUTORIZACIÓN
//     [CU-02] Esto es el "TODO" que hoy está comentado en el Program.cs real.
//     El middleware que valida el JWT NO se escribe: es el AuthenticationMiddleware
//     de ASP.NET Core, configurado aquí y activado con UseAuthentication() abajo.
// ───────────────────────────────────────────────────────────────────────────────

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            // Emisor y audiencia: impiden que un token emitido por otro sistema
            // que casualmente comparta clave sea aceptado aquí.
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],

            // La firma es lo que hace stateless al JWT: se verifica con la clave,
            // sin consultar la base de datos. Ver 04-sessions-vs-jwt.md.
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt["Secret"]!)),

            // [RN-20.3] El token de acceso caduca a los 15 minutos.
            ValidateLifetime = true,

            // Por defecto son 5 minutos de tolerancia de reloj. Con tokens de 15
            // minutos, 5 de margen es un 33% extra de vida: se reduce a 30 s.
            ClockSkew = TimeSpan.FromSeconds(30),

            // El claim "sub" del JWT lleva el user_id. Sin esta línea, .NET lo
            // renombra al URI largo de WS-Federation y User.FindFirst("sub")
            // devuelve null. Fuente clásica de una hora perdida.
            NameClaimType = "sub",
        };

        options.Events = new JwtBearerEvents
        {
            // [EC-50.1] Sin esto, un 401 sale con cuerpo vacío: el cliente no
            // puede distinguir "token caducado" de "no envié token".
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = 401,
                    Title = "ERROR_UNAUTHORIZED",
                    Detail = "El token de acceso falta, es inválido o ha caducado.",
                });
            },
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Todo endpoint exige autenticación salvo que lleve [AllowAnonymous].
    // Política de fallo seguro: olvidarse de poner [Authorize] en un endpoint
    // nuevo lo deja protegido, no abierto. Los únicos anónimos serán el
    // registro (CU-01), el login (CU-02), el refresco y las consultas
    // públicas de planos (CU-15, CU-16).
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    // Ejemplo de política con nombre, si más adelante hiciera falta distinguir
    // al propietario de un plano. OJO: la propiedad de un plano es una regla de
    // NEGOCIO (RN-30), y su sitio natural es el manejador, no la capa HTTP.
    // options.AddPolicy("EsPropietarioDelPlano", p => p.Requirements.Add(...));
});

// ───────────────────────────────────────────────────────────────────────────────
//  4. CORS
//     Necesario en desarrollo: la SPA corre en el puerto de Vite y la API en el
//     5058, luego son orígenes distintos. En despliegue NO hará falta, porque
//     dist/ se sirve desde el wwwroot de esta misma API (mismo origen).
// ───────────────────────────────────────────────────────────────────────────────

const string PoliticaSpa = "spa-desarrollo";

builder.Services.AddCors(options => options.AddPolicy(PoliticaSpa, policy =>
{
    policy.WithOrigins(builder.Configuration["Cors:Origenes"]!.Split(';'))
          .AllowAnyHeader()
          .AllowAnyMethod();

    // NO se usa AllowCredentials(): el token de acceso viaja en la cabecera
    // Authorization, no en una cookie. Y AllowAnyOrigin() + AllowCredentials()
    // es ilegal según la especificación de CORS; el navegador lo rechaza.
}));

// ───────────────────────────────────────────────────────────────────────────────
//  5. LIMITACIÓN DE TASA
//     [RN-SEG-01] Argon2 está calibrado para ser lento a propósito. Sin límite,
//     ese coste se vuelve en tu contra: un atacante que dispare mil logins por
//     segundo tumba el servidor sin acertar ni una contraseña.
// ───────────────────────────────────────────────────────────────────────────────

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Cubo de fichas por IP para los endpoints anónimos de autenticación.
    options.AddPolicy("auth", context => RateLimitPartition.GetTokenBucketLimiter(
        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        factory: _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = 10,                                  // ráfaga máxima
            TokensPerPeriod = 5,                              // recarga
            ReplenishmentPeriod = TimeSpan.FromMinutes(1),
            QueueLimit = 0,                                   // no encolar: rechazar
        }));

    // Límite general, más holgado, para el resto de la API ya autenticada.
    options.AddPolicy("general", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.User.FindFirst("sub")?.Value
                      ?? context.Connection.RemoteIpAddress?.ToString()
                      ?? "desconocida",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 100,
            Window = TimeSpan.FromMinutes(1),
        }));
});

// ───────────────────────────────────────────────────────────────────────────────
//  6. CAPA DE APLICACIÓN — los manejadores de casos de uso
//
//     Sin MediatR (decisión cerrada del proyecto): los manejadores se inyectan
//     directamente en los controladores. El precio es este bloque de registros;
//     la ganancia es que no hay indirección mágica y la navegación del código es
//     literal (Ctrl+clic desde el controlador lleva al manejador).
//
//     TODOS SCOPED: dependen de IAppDbContext, que es scoped. Un manejador
//     singleton que dependiera de IAppDbContext sería una dependencia cautiva
//     y ni siquiera arrancaría en Development (ValidateScopes).
//
//     En la práctica esto se extraerá a un AddApplication() en Tfg.Application,
//     simétrico al AddInfrastructure() que ya existe. Aquí se enumeran uno a uno
//     solo para que se vea el mapa completo de casos de uso.
// ───────────────────────────────────────────────────────────────────────────────

builder.Services.AddApplication();

/*  Lo que AddApplication() registraría por dentro:

    ── Cuenta de usuario ──────────────────────────────────────────────────────
    services.AddScoped<RegisterUserHandler>();        // CU-01  RN-10.1/.2/.3
    services.AddScoped<LoginUserHandler>();           // CU-02  RN-20.1/.2/.3
    services.AddScoped<LogoutHandler>();              // CU-03  RN-20.5 (Logout)
    services.AddScoped<RefreshTokenHandler>();        //        RN-20.4  ← no es CU:
                                                      //        no lo inicia un actor,
                                                      //        lo dispara el cliente
    services.AddScoped<ChangePasswordHandler>();      // CU-04  RN-20.5 (PasswordChanged)
    services.AddScoped<DeleteAccountHandler>();       // CU-05  RN-70
    services.AddScoped<GetUserProfileHandler>();      // CU-06

    ── Planos ─────────────────────────────────────────────────────────────────
    services.AddScoped<CreateLayoutHandler>();        // CU-07  patrón "ID First":
                                                      //        fila con is_active=FALSE
                                                      //        y se devuelve el layout_id
    services.AddScoped<UpdateLayoutHandler>();        // CU-08
    services.AddScoped<ForkLayoutHandler>();          // CU-09
    services.AddScoped<LinkLayoutToPoiHandler>();     // CU-10  RN-40.1
    services.AddScoped<PublishLayoutHandler>();       // CU-11  is_active = TRUE
    services.AddScoped<ImportLayoutHandler>();        // CU-12  [Tu Biblioteca]
    services.AddScoped<DeleteLayoutHandler>();        // CU-13  RN-70.5
    services.AddScoped<GetLibraryHandler>();          // CU-14
    services.AddScoped<GetLayoutHandler>();           // CU-15
    services.AddScoped<ListLayoutsByPoiHandler>();    // CU-16
    services.AddScoped<ToggleUpvoteHandler>();        // CU-17  RN-40.2

    ── [SIN CU] Listas de la compra ───────────────────────────────────────────
    Descritas en diseño-tfg.md#funcionalidades-usuario-listas, sin CU asignado.
    services.AddScoped<CreateShoppingListHandler>();
    services.AddScoped<AddListItemHandler>();
    services.AddScoped<RemoveListItemHandler>();
    services.AddScoped<AutocompleteTermsHandler>();   // el índice gin_trgm_ops

    ── [SIN CU] Precios, recomendador y recetas ───────────────────────────────
    services.AddScoped<ScanListPricesHandler>();      // escaneo de precios
    services.AddScoped<ComparePricesHandler>();       // comparativa entre sitios
    services.AddScoped<RecommendProductsHandler>();   // co-ocurrencia
    services.AddScoped<SuggestRecipeHandler>();       // IA

    ── [SIN CU] Ruta sobre el plano ───────────────────────────────────────────
    services.AddScoped<ComputeRouteHandler>();        // plano → grafo → recorrido
*/

// ───────────────────────────────────────────────────────────────────────────────
//  7. INFRAESTRUCTURA — el composition root
//     [HOY] Una línea que esconde Tfg.Infrastructure/DependencyInjection.cs.
//     Es el ÚNICO punto por el que Tfg.Api conoce implementaciones concretas.
// ───────────────────────────────────────────────────────────────────────────────

builder.Services.AddInfrastructure(builder.Configuration);

/*  Lo que AddInfrastructure() tendrá dentro cuando esté completo.
    Cada línea rellena un puerto declarado en Application/Common/Interfaces/.

    ── Persistencia ───────────────────────────────────────────────────────────
    [HOY] services.AddDbContext<AppDbContext>(...);                    // Scoped
    [HOY] services.AddScoped<IAppDbContext>(sp =>                      // reenvío:
              sp.GetRequiredService<AppDbContext>());                  // UNA instancia
                                                                       // vista con dos
                                                                       // nombres

          // Consultas complejas que no caben en IAppDbContext (EC-40.5, regla 4
          // de file_structure.md). Solo donde hay complejidad REAL:
          services.AddScoped<ICoOccurrenceQuery, CoOccurrenceQuery>();
          services.AddScoped<ILayoutsByPoiQuery, LayoutsByPoiQuery>();

    ── Identidad ──────────────────────────────────────────────────────────────
    [HOY] services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
          // Singleton: función pura, sin estado, cara de configurar. RN-SEG-01.

          services.AddScoped<ITokenService, JwtTokenService>();
          // Emite el JWT y genera/hashea el secreto del token de refresco
          // (RN-SEG-02: SHA-256 hex de 64 caracteres, nunca el secreto en claro).
          // Scoped por consistencia con el resto de la petición.

          services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
          // Lee el claim "sub" de HttpContext.User. Deja que un manejador sepa
          // QUIÉN pide sin recibir HttpContext, que es un tipo de ASP.NET Core y
          // no puede aparecer en Application (EC-40.1 / regla de dependencias).
          services.AddHttpContextAccessor();   // ← requisito de lo anterior

    ── Reloj ──────────────────────────────────────────────────────────────────
          services.AddSingleton(TimeProvider.System);
          // TimeProvider es el reloj inyectable de .NET 8+. Sustituye a
          // DateTimeOffset.UtcNow y hace verificables las reglas con fechas:
          // los 15 min, los 7 días y los 30 días de RN-20.3, y la purga de
          // planos inactivos de más de un día. Sin él, probar "el token
          // caduca a los 7 días" exige esperar siete días.

    ── Servicios externos (HttpClient con reintentos) ──────────────────────────
          services.AddHttpClient<IPlaceLookup, GoogleMapsPlaceLookup>()
                  .AddStandardResilienceHandler();
          // AddHttpClient (fábrica tipada) evita los dos fallos opuestos del
          // HttpClient: crear uno por llamada agota los sockets, y reutilizar
          // uno estático ignora los cambios de DNS.

          services.AddHttpClient<IRecipeSuggester, AiRecipeSuggester>()
                  .AddStandardResilienceHandler();

          services.AddHttpClient<IPriceScraper, AngleSharpPriceScraper>();
          // AngleSharp parsea el HTML. Un adaptador por sitio compatible,
          // en Infrastructure/Scraping/.

    ── Trabajo en segundo plano ───────────────────────────────────────────────
          services.AddHostedService<PriceScrapingService>();
          // BackgroundService + PeriodicTimer, dentro del proceso de la API.
          // ⚠️ SINGLETON: NO puede inyectar IAppDbContext (dependencia cautiva).
          //    Inyecta IServiceScopeFactory y abre un ámbito por vuelta:
          //        using var scope = scopeFactory.CreateScope();
          //    Mismo patrón que el seeder del Program.cs real.

          services.AddHostedService<InactiveLayoutPurgeService>();
          // Purga las filas is_active = FALSE de más de un día (patrón ID First).
*/

// ═══════════════════════════════════════════════════════════════════════════════
var app = builder.Build();   // ⚡ FRONTERA — el contenedor queda cerrado
// ═══════════════════════════════════════════════════════════════════════════════

// ╔═══════════════════════════════════════════════════════════════════════════╗
// ║  FASE 2 — LA PIPELINE                                                     ║
// ║                                                                           ║
// ║  El ORDEN ES SEMÁNTICO, no estético. Cada Use() envuelve a todos los      ║
// ║  siguientes: es una cebolla, no una fila. Ver 02-inyeccion-y-pipeline.md. ║
// ╚═══════════════════════════════════════════════════════════════════════════╝

// [HOY] Solo en Development: exponer el mapa de la API y sembrar el catálogo.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await CatalogSeeder.SeedAsync(db, CancellationToken.None);
}
else
{
    // HSTS: indica al navegador que nunca use http:// con este dominio.
    // Solo en producción; en localhost ensucia el navegador durante meses.
    app.UseHsts();
}

// ─── ① LA CAPA MÁS EXTERNA ─────────────────────────────────────────────────────
// [HOY] Va PRIMERO porque solo protege lo que queda dentro de él. Usa el
// AppExceptionHandler registrado en la fase 1 y el formato de AddProblemDetails.
app.UseExceptionHandler();

// [HOY] Pone cuerpo ProblemDetails a las respuestas de error que salgan vacías
// (un 404 de ruta inexistente, por ejemplo).
app.UseStatusCodePages();

// Identificador por petición en el ámbito de trazas. Este SÍ es middleware
// propio: no existe de serie y correlaciona todas las líneas de log de una
// misma petición. Va pronto para que cubra el máximo posible de la cebolla.
app.UseMiddleware<RequestIdMiddleware>();

// ─── ② TRANSPORTE ──────────────────────────────────────────────────────────────
app.UseHttpsRedirection();   // [HOY]

// ─── ③ ARCHIVOS ESTÁTICOS ──────────────────────────────────────────────────────
// ANTES de la autenticación: servir un .js no requiere saber quién eres, y
// ponerlo aquí evita verificar una firma criptográfica por cada recurso que
// pide el navegador.
app.UseStaticFiles();

// ─── ④ CORS ────────────────────────────────────────────────────────────────────
// ⚠️ ANTES de UseAuthentication/UseAuthorization, SIEMPRE.
// La petición OPTIONS de comprobación previa (preflight) que envía el navegador
// NO lleva la cabecera Authorization. Si CORS va detrás de la autorización, ese
// OPTIONS recibe un 401 y el navegador lo reporta como error de CORS, cuando en
// realidad es un problema de orden. Síntoma característico: funciona en Postman
// (que no hace preflight) y falla en el navegador.
if (app.Environment.IsDevelopment())
{
    app.UseCors(PoliticaSpa);
}

// ─── ⑤ LIMITACIÓN DE TASA ──────────────────────────────────────────────────────
// Antes de la autenticación: rechazar por cuota debe ser más barato que
// verificar una firma, y quien abusa suele no estar autenticado.
app.UseRateLimiter();

// ─── ⑥ IDENTIDAD ───────────────────────────────────────────────────────────────
// ⚠️ ESTE ES EL "MIDDLEWARE DE VALIDACIÓN DEL JWT" — y no lo escribes tú.
// Lee Authorization: Bearer <jwt>, verifica firma, emisor, audiencia y
// caducidad con lo configurado en la fase 1, y rellena HttpContext.User.
// Si NO hay cabecera, no falla: deja el usuario anónimo y sigue.
app.UseAuthentication();     // ¿quién eres?

// [HOY] Lee los [Authorize] del endpoint y los compara con HttpContext.User.
// ⚠️ En el Program.cs real esta línea YA ESTÁ pero la de arriba NO. Esa
// asimetría hace que todo [Authorize] devuelva 401 siempre, en silencio.
app.UseAuthorization();      // ¿puedes?

// ─── ⑦ DESTINO ─────────────────────────────────────────────────────────────────
// [HOY] Los endpoints. Todo lo anterior era tránsito.
app.MapControllers().RequireRateLimiting("general");

// ─── ⑧ LA SPA, AL FINAL ────────────────────────────────────────────────────────
// La SPA enruta en cliente: /planos/3 no existe como ruta del servidor. Sin
// esta línea, recargar ahí devuelve 404.
// ⚠️ DESPUÉS de MapControllers(): si fuera antes se tragaría también /api/...
// y todas las llamadas devolverían el HTML de la SPA en lugar de JSON.
app.MapFallbackToFile("index.html");

app.Run();   // bloquea hasta el apagado

/// <summary>
/// [HOY] Declarado explícitamente para que <c>WebApplicationFactory&lt;Program&gt;</c>
/// pueda referenciarlo desde el proyecto de pruebas de integración: el tipo que
/// genera el compilador a partir de los top-level statements es <c>internal</c>.
/// </summary>
public partial class Program;

// ═══════════════════════════════════════════════════════════════════════════════
//  RESUMEN DEL ORDEN DE LA PIPELINE — memorízalo, es la fuente del 80% de los
//  fallos silenciosos de arranque en ASP.NET Core:
//
//    ExceptionHandler → StatusCodePages → RequestId → HttpsRedirection →
//    StaticFiles → Cors → RateLimiter → Authentication → Authorization →
//    MapControllers → MapFallbackToFile
//
//  Las tres reglas de las que se deduce el resto:
//    · el manejador de excepciones va el primero (solo protege lo de dentro);
//    · CORS va antes que la autenticación (por el preflight sin Authorization);
//    · autenticación va antes que autorización (uno rellena, el otro consulta).
// ═══════════════════════════════════════════════════════════════════════════════
