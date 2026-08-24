using Tfg.Infrastructure;
using Tfg.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Controladores con atributos ([ApiController]), no Minimal APIs.
builder.Services.AddControllers();

// Errores en formato ProblemDetails (RFC 7807).
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi();

// Composition root: registra persistencia, hashing, scraping, Maps, IA y JWT.
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Environment.IsDevelopment())
{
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
