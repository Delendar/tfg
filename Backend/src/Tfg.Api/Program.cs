using Tfg.Api.Middleware;
using Tfg.Infrastructure;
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

// TODO: AddAuthentication().AddJwtBearer(...) + app.UseAuthentication() al
// implementar CU-02 (inicio de sesión) y los tokens de refresco.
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
