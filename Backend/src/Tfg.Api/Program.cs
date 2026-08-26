using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Tfg.Api.Middleware;
using Tfg.Infrastructure;
using Tfg.Infrastructure.Identity;
using Tfg.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Controladores con atributos ([ApiController]), no Minimal APIs.
builder.Services.AddControllers();

// Errores en formato ProblemDetails (RFC 7807).
builder.Services.AddProblemDetails();

// El UseExceptionHandler() de más abajo ya estaba en el pipeline, pero sin ningún
// manejador registrado no tenía a quién llamar (EC-50.1).
builder.Services.AddExceptionHandler<AppExceptionHandler>();

// EC-40.8: el reloj se inyecta. Sin esto no se puede probar la caducidad de una
// sesión (RN-20.3) sin dormir la prueba quince minutos.
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddOpenApi();

// Opciones de sesión y JWT. ValidateOnStart: sin Jwt:Secret la aplicación no arranca,
// en vez de fallar en la primera petición autenticada (RN-20.3, RN-SEG-02).
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;

        // Sin esto el manejador reescribe 'sub' como ClaimTypes.NameIdentifier, y el
        // claim 'sid' de RN-20.5 dejaría de leerse por su nombre.
        bearer.MapInboundClaims = false;

        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
            ValidateLifetime = true,

            // Por omisión son cinco minutos: un token de quince valdría veinte, y la
            // prueba de caducidad de RN-20.3 no ejercería nada.
            ClockSkew = TimeSpan.Zero,
        };

        bearer.Events = JwtBearerProblemEvents.Create();
    });

// Composition root: registra persistencia, hashing, scraping, Maps, IA y JWT.
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // El catálogo normalizado es de solo lectura para el usuario: lo carga el
    // sistema. En despliegue se siembra como paso de puesta en marcha, no en
    // cada arranque.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await CatalogSeeder.SeedAsync(db, CancellationToken.None);
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();

// El orden importa y no es intercambiable: UseAuthorization() sin UseAuthentication()
// delante devuelve 401 a todo, con token válido y sin ningún mensaje que oriente.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// En despliegue, tfgweb/dist/ se copia a wwwroot y la SPA se sirve desde aquí:
// app.UseStaticFiles();
// app.MapFallbackToFile("index.html");

app.Run();

/// <summary>
/// Declarado explícitamente para que <c>WebApplicationFactory&lt;Program&gt;</c>
/// pueda referenciarlo desde el proyecto de pruebas de integración.
/// </summary>
public partial class Program;
