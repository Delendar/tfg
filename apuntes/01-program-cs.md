# 01 — `Program.cs`: anatomía del arranque

> Fichero explicado: `Backend/src/Tfg.Api/Program.cs`
> Prerrequisito: ninguno. Este es el punto de entrada del backend entero.

---

## 1. El problema que resuelve

Cuando ejecutas `dotnet run --project Backend/src/Tfg.Api`, el sistema operativo arranca un proceso
y necesita saber **una** cosa: qué código ejecutar primero. En una aplicación de consola eso es un
`Main`. Una API web tiene el mismo requisito, solo que «ejecutar» significa aquí algo más largo:

1. leer configuración (cadena de conexión, secreto del JWT, puerto),
2. construir los objetos que la aplicación necesitará durante toda su vida (el pool de conexiones a
   PostgreSQL, el hasher de contraseñas, los manejadores de casos de uso),
3. decidir qué le pasa a cada petición HTTP que entre y en qué orden,
4. abrir el socket y quedarse escuchando.

`Program.cs` es el fichero que hace esas cuatro cosas y **nada más**. Todo lo que ves en él es
arranque; ni una línea de lógica de negocio. Esa es la razón de que sea tan corto hoy y de que vaya
a crecer bastante (ver `03-Program.futuro.cs`).

### ¿Dónde está el `Main`?

No hay ninguno, y sin embargo el programa arranca. Esto se llama **programa de nivel superior**
(*top-level statements*), y existe desde C# 9. El compilador ve un fichero con instrucciones
sueltas en la raíz del proyecto y genera por ti:

```csharp
// Lo que el compilador escribe a partir de tu Program.cs
internal class Program
{
    private static async Task Main(string[] args)
    {
        // ... aquí dentro va, literalmente, tu fichero entero
    }
}
```

Tres consecuencias que conviene interiorizar porque explican rarezas del fichero:

- **El parámetro `args` existe aunque no lo declares.** Por eso puedes escribir
  `WebApplication.CreateBuilder(args)` sin haberlo definido: te lo pone el compilador.
- **Puedes usar `await` en la raíz del fichero.** El `Main` generado es `async Task` si detecta un
  `await` en cualquier parte. Por eso el `await CatalogSeeder.SeedAsync(...)` funciona sin envolverlo
  en nada.
- **Solo puede haber un fichero así por proyecto**, y sus instrucciones deben ir *antes* de
  cualquier declaración de tipo. Esto explica por qué `public partial class Program;` está al final
  del fichero y no puede subirse.

---

## 2. Las dos fases: `builder` y `app`

Esta es **la idea estructural más importante del fichero**. Míralo con los ojos entrecerrados:

```text
var builder = WebApplication.CreateBuilder(args);

   ┌────────────────────────────────────────────┐
   │  FASE 1 — CONFIGURACIÓN                    │
   │  builder.Services.Add...()                 │
   │  builder.Configuration                     │
   │                                            │
   │  «Qué piezas van a existir»                │
   │  Aquí NO se crea ningún objeto de servicio;│
   │  solo se apuntan recetas en una lista.     │
   └────────────────────────────────────────────┘

var app = builder.Build();        ← ⚡ LA FRONTERA

   ┌────────────────────────────────────────────┐
   │  FASE 2 — EJECUCIÓN                        │
   │  app.Use...()  app.Map...()                │
   │                                            │
   │  «Qué le pasa a cada petición»             │
   │  El contenedor ya está cerrado: aquí ya no │
   │  se pueden registrar servicios nuevos.     │
   └────────────────────────────────────────────┘

app.Run();                        ← bloquea: escucha hasta Ctrl+C
```

`builder.Build()` es una frontera dura, no una convención de estilo. En ese instante ASP.NET Core
toma la lista de recetas acumulada en `builder.Services` y construye el **contenedor de inyección de
dependencias** definitivo (`IServiceProvider`), que a partir de ahí es de solo lectura. Si intentas
`builder.Services.AddScoped<...>()` después del `Build()`, obtienes una `InvalidOperationException`
en tiempo de ejecución con el mensaje *«Services cannot be modified after the ServiceProvider has
been created»*.

> **El error típico**
> Confundir «he registrado el servicio» con «he creado el servicio». `builder.Services.AddScoped<IFoo, Foo>()`
> **no construye ningún `Foo`**. Solo anota: *«si alguien pide un `IFoo`, fabrica un `Foo` y reutilízalo
> durante la petición»*. El primer `Foo` real no nace hasta que llega una petición HTTP que lo necesite.
> Esta distinción se desarrolla entera en `02-inyeccion-y-pipeline.md`.

`app.Run()` es la tercera pieza estructural: **bloquea el hilo**. Todo lo que escribas después de
`app.Run()` no se ejecuta hasta que el servidor se apaga. Es la razón de que el `public partial class
Program;` de después no sea código muerto: es una *declaración de tipo*, no una instrucción, y las
declaraciones no se ejecutan.

---

## 3. Recorrido línea a línea (fase 1)

```csharp
using Tfg.Infrastructure;
using Tfg.Infrastructure.Persistence;
```

Solo dos `using`, y ambos apuntan a `Tfg.Infrastructure`. Fíjate en lo que **no** hay: ni
`using Microsoft.AspNetCore.Builder`, ni `using Microsoft.Extensions.DependencyInjection`, ni
`using System`. Los aporta `<ImplicitUsings>enable</ImplicitUsings>` de
`Backend/Directory.Build.props`, que en un proyecto `Microsoft.NET.Sdk.Web` inyecta el conjunto
habitual de espacios de nombres de ASP.NET Core.

Que los dos únicos `using` explícitos sean de `Infrastructure` es exactamente lo que predice la
arquitectura: **`Api` referencia a `Infrastructure` solo para el arranque**. Y `TreatWarningsAsErrors`
más IDE0005 garantizan que si alguna vez sobra un `using`, la compilación falla. Un `using` de más
aquí no es cosmética: sería la primera señal de una fuga de capas.

```csharp
var builder = WebApplication.CreateBuilder(args);
```

Esta línea hace mucho más de lo que parece. `CreateBuilder` no es un constructor vacío: aplica el
*host* por defecto de ASP.NET Core, que ya trae montado:

| Lo que trae de serie | Para qué |
|---|---|
| Cadena de configuración por capas | `appsettings.json` → `appsettings.{Environment}.json` → user-secrets (solo en Development) → variables de entorno → argumentos de línea de comandos. **Cada capa pisa a la anterior.** |
| Registro de trazas (*logging*) | Consola y depurador, disponibles vía `ILogger<T>` inyectable |
| El servidor Kestrel | El servidor HTTP propiamente dicho |
| El entorno | `builder.Environment`, leído de `DOTNET_ENVIRONMENT` / `ASPNETCORE_ENVIRONMENT` |

Ese orden de capas de configuración es la razón operativa de la nota de `CLAUDE.md`: en desarrollo,
`ConnectionStrings:DefaultConnection` vive en los user-secrets de `Tfg.Api`; en despliegue, en una
variable de entorno `ConnectionStrings__DefaultConnection`. Es el mismo valor leído por dos capas
distintas de la misma cadena, y por eso el código que lo consume no cambia entre entornos.

> **Por qué el doble guion bajo `__`**
> Las variables de entorno no admiten `:` en su nombre en todos los sistemas operativos. .NET traduce
> `__` a `:` al leerlas. `ConnectionStrings__DefaultConnection` y `ConnectionStrings:DefaultConnection`
> son la misma clave.

```csharp
// Controladores con atributos ([ApiController]), no Minimal APIs.
builder.Services.AddControllers();
```

Registra todo el aparato de MVC-sin-vistas: el descubrimiento de clases que heredan de
`ControllerBase`, el enrutado por atributos (`[HttpGet("{id}")]`), el enlazado de modelos
(*model binding*) que convierte el JSON del cuerpo en tu clase C#, y la serialización de vuelta con
`System.Text.Json`.

Es la contrapartida de una decisión ya cerrada del proyecto: **controladores, no Minimal APIs**. La
diferencia práctica es dónde vive la definición del endpoint. Con Minimal APIs sería
`app.MapPost("/api/auth/login", ...)` aquí mismo, en `Program.cs`; con controladores, la ruta vive
como atributo junto al método que la sirve, en `Controllers/AuthController.cs`, y `Program.cs` se
limita a decir «búscalos y móntalos» (`app.MapControllers()`, ya en la fase 2). Con 17 casos de uso
y creciendo, mantener `Program.cs` ignorante de las rutas concretas es lo que impide que se convierta
en un fichero de 400 líneas.

```csharp
// Errores en formato ProblemDetails (RFC 7807).
builder.Services.AddProblemDetails();
```

Registra el generador de `ProblemDetails`, el formato de error estándar de la RFC 7807: un JSON con
`type`, `title`, `status`, `detail` e `instance`. Es lo que impone **EC-50.1**.

Por sí solo este registro casi no hace nada visible; su efecto aparece combinado con
`app.UseExceptionHandler()` y `app.UseStatusCodePages()` de la fase 2. Ese trío es el que garantiza
que un cliente nunca reciba un cuerpo vacío ni una página HTML de error: siempre
`application/problem+json`.

```csharp
builder.Services.AddOpenApi();
```

Registra el generador del documento OpenAPI (antes conocido por el nombre de su interfaz gráfica,
Swagger). Ojo al matiz: **esto se registra siempre, pero solo se expone en Development** — el
`app.MapOpenApi()` de la fase 2 está dentro de un `if`. Registrar el servicio es barato; publicar el
mapa completo de tu API en producción es regalar reconocimiento a quien te ataque.

```csharp
// Composition root: registra persistencia, hashing, scraping, Maps, IA y JWT.
builder.Services.AddInfrastructure(builder.Configuration);
```

Una sola línea que esconde todo `Tfg.Infrastructure/DependencyInjection.cs`. Es el patrón
**composition root** y merece su propia sección, en `02-inyeccion-y-pipeline.md`.

Lo importante que debes retener aquí: es el **único** punto por el que `Tfg.Api` conoce las
implementaciones concretas. `Program.cs` no menciona jamás `AppDbContext`, ni `Npgsql`, ni
`Argon2PasswordHasher` en un registro. (Sí menciona `AppDbContext` más abajo, en el seeder, y eso es
una excepción deliberada que comentamos en la sección 4.)

---

## 4. Recorrido línea a línea (fase 2)

```csharp
var app = builder.Build();
```

La frontera. A partir de aquí `app` es a la vez el **host** (sabe arrancar y parar) y el
**constructor de la pipeline** (`IApplicationBuilder`).

```csharp
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    ...
}
```

`IsDevelopment()` no adivina nada: lee la variable de entorno `ASPNETCORE_ENVIRONMENT` y la compara
con la cadena `"Development"`. En tu máquina la fija `Properties/launchSettings.json`; en un
servidor, la ausencia de esa variable hace que el entorno sea `Production` por defecto. Es un
**fallo seguro**: si te olvidas de configurar el servidor, se comporta como producción, no como
desarrollo.

```csharp
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await CatalogSeeder.SeedAsync(db, CancellationToken.None);
```

Estas tres líneas son el pasaje más denso del fichero. Vamos por partes.

**Por qué hace falta un `scope`.** `AppDbContext` está registrado como `Scoped`: el contenedor está
preparado para dar una instancia *por petición HTTP*, y a destruirla cuando la petición termina. Pero
aquí estamos en el arranque: **no hay ninguna petición HTTP**, luego no hay ámbito del que colgar la
instancia. Pedir directamente `app.Services.GetRequiredService<AppDbContext>()` lanzaría:

```text
InvalidOperationException: Cannot resolve scoped service 'AppDbContext'
from root provider.
```

`CreateScope()` fabrica un ámbito artificial que hace de sustituto de la petición inexistente. El
`using` garantiza que al salir del bloque el ámbito se destruye y con él el `DbContext`, cerrando su
conexión. **Este mismo patrón reaparecerá en el `BackgroundService` del scraping**, y por la misma
razón: un `BackgroundService` es singleton y vive fuera del ciclo de las peticiones, así que tiene
que abrir su propio ámbito en cada vuelta del temporizador.

**Por qué `GetRequiredService` y no `GetService`.** `GetService<T>()` devuelve `null` si el tipo no
está registrado; `GetRequiredService<T>()` lanza una excepción con un mensaje claro. En el arranque
siempre quieres la segunda: si falta un registro, quieres enterarte ahora y de forma ruidosa, no
recibir un `null` que reviente diez líneas después con una `NullReferenceException` sin contexto.

**Por qué se pide `AppDbContext` y no `IAppDbContext`.** Es la excepción deliberada a la regla de
capas. `IAppDbContext` es la vista *reducida* que la capa de aplicación necesita —hoy un solo `DbSet`,
el de `Users`—, mientras que el seeder es código de infraestructura y necesita el contexto completo,
con sus dieciocho `DbSet`. La regla «`Application` solo ve `IAppDbContext`» sigue intacta porque el
seeder no está en `Application`, sino en `Tfg.Infrastructure/Persistence/`.

**Por qué solo en Development.** El comentario del código lo dice: en despliegue la siembra es un
paso de puesta en marcha, no algo que ocurra en cada arranque. Sembrar en cada arranque de producción
significa pagar el coste en cada reinicio y, peor, tener el código de siembra corriendo contra la
base de datos real sin supervisión.

```csharp
app.UseExceptionHandler();
app.UseStatusCodePages();
```

Aquí empieza la **pipeline de middleware** propiamente dicha, y el orden pasa a ser crítico. El
desarrollo completo está en `02-inyeccion-y-pipeline.md`; el resumen:

- `UseExceptionHandler()` va **el primero** porque es el que envuelve a todos los demás. Si algo
  lanza una excepción no capturada más adentro, este la atrapa y la convierte en un `ProblemDetails`
  con estado 500. Ponerlo el segundo dejaría al primero fuera de su protección.
- `UseStatusCodePages()` cubre el caso complementario: una respuesta que ya tiene un código de error
  (404, 401) pero **cuerpo vacío**. Le pone un cuerpo `ProblemDetails`. Sin él, un 404 devuelve cero
  bytes y el cliente no puede distinguir «no existe» de «el servidor se cayó».

Nota de estilo del proyecto: no llevan argumentos. Sobrecargas como
`UseExceptionHandler("/error")` existen, pero al haber llamado a `AddProblemDetails()` en la fase 1,
la versión sin argumentos ya produce el formato que exige EC-50.1.

```csharp
app.UseHttpsRedirection();
```

Responde con un `307 Temporary Redirect` a la versión `https://` de la URL cuando la petición llega
por `http://`. De ahí los dos perfiles de arranque que documenta `CLAUDE.md`: `http://localhost:5058`
y `https://localhost:7148`.

```csharp
// TODO: AddAuthentication().AddJwtBearer(...) + app.UseAuthentication() al
// implementar CU-02 (inicio de sesión) y los tokens de refresco.
app.UseAuthorization();
```

**Aquí está el hueco más importante del fichero, y es el que motiva tu pregunta sobre el middleware
del JWT.** Merece detalle.

Autenticación y autorización son dos middleware distintos con dos preguntas distintas:

| Middleware | Pregunta que responde | Qué hace exactamente |
|---|---|---|
| `UseAuthentication()` | *¿quién eres?* | Lee la cabecera `Authorization: Bearer <jwt>`, **verifica la firma**, comprueba la caducidad, y si todo cuadra rellena `HttpContext.User` con los *claims* del token. Si no hay cabecera, **no falla**: deja `HttpContext.User` anónimo y sigue. |
| `UseAuthorization()` | *¿puedes hacer esto?* | Mira los atributos `[Authorize]` del endpoint que va a ejecutarse y compara con lo que haya en `HttpContext.User`. Si el endpoint exige autenticación y el usuario es anónimo, corta con `401`; si está autenticado pero no cumple la política, `403`. |

**Hoy el fichero tiene el segundo pero no el primero**, y esa asimetría es una trampa clásica de
ASP.NET Core: no da error de compilación, no da error de arranque, y `UseAuthorization()` sin
`UseAuthentication()` delante hace que **cualquier `[Authorize]` devuelva 401 siempre**, porque
`HttpContext.User` nunca llega a rellenarse. En este repositorio no se nota porque todavía no hay
ningún controlador; en cuanto se implemente CU-02, se notaría de inmediato.

Y aquí va la corrección a tu intuición: **sí hace falta un middleware para validar el JWT, pero no
lo escribes tú**. Es el `AuthenticationMiddleware` que ya trae ASP.NET Core. Tu trabajo es solo:

1. **fase 1** — `builder.Services.AddAuthentication(...).AddJwtBearer(options => ...)`, donde
   configuras el emisor, la audiencia y la clave de firma (`Jwt:Secret`);
2. **fase 2** — `app.UseAuthentication()` justo antes de `app.UseAuthorization()`.

El paquete ya está instalado: `Microsoft.AspNetCore.Authentication.JwtBearer` 9.0.18 figura en
`Tfg.Api.csproj`. Escribir un middleware propio para verificar firmas HMAC sería reimplementar peor
una pieza ya probada y auditada. `02-inyeccion-y-pipeline.md` desarrolla en qué casos **sí** está
justificado escribir middleware propio en este proyecto.

```csharp
app.MapControllers();
```

Recorre los ensamblados, encuentra las clases `[ApiController]` y registra una ruta por cada método
de acción. Va **al final** de la pipeline porque los endpoints son el destino: todo lo anterior es
tránsito.

```csharp
// En despliegue, tfgweb/dist/ se copia a wwwroot y la SPA se sirve desde aquí:
// app.UseStaticFiles();
// app.MapFallbackToFile("index.html");
```

El segundo `TODO` comentado. Recuerda por qué hace falta el `MapFallbackToFile`: la SPA enruta en
cliente, así que la ruta `/planos/3` **no existe en el servidor**. Sin el fallback, recargar la página
ahí devuelve 404. Con él, el servidor entrega `index.html` y React Router resuelve la ruta en el
navegador.

> **El error típico**
> Poner el fallback *antes* de `MapControllers()`. Se tragaría también las rutas `/api/...`, y todas
> tus llamadas a la API empezarían a devolver el HTML de la SPA en lugar de JSON. El orden correcto
> es: controladores primero, fallback al final.

```csharp
app.Run();
```

Arranca Kestrel y **bloquea** hasta que el proceso reciba una señal de apagado.

---

## 5. El `public partial class Program;` del final

```csharp
/// <summary>
/// Declarado explícitamente para que <c>WebApplicationFactory&lt;Program&gt;</c>
/// pueda referenciarlo desde el proyecto de pruebas de integración.
/// </summary>
public partial class Program;
```

Vuelve a la sección 2: el compilador genera una clase `Program` a partir de los *top-level
statements*, pero la genera **`internal`**. Un tipo `internal` solo es visible dentro de su propio
ensamblado, así que `Tfg.Api.IntegrationTests` no puede escribir
`WebApplicationFactory<Program>` — no ve el tipo.

La solución es esta línea. Al declarar tú mismo `public partial class Program`, el compilador fusiona
su parte generada con la tuya (eso significa `partial`), y el resultado hereda tu modificador de
acceso: `public`. Es una declaración vacía cuyo único efecto es cambiar la visibilidad.

Detalles que suelen despistar:

- **El `;` en vez de `{ }`** es la sintaxis de *cuerpo vacío* de C# 12. `public partial class Program { }`
  es equivalente y también correcto.
- **Tiene que ir después de las instrucciones.** Los *top-level statements* deben preceder a
  cualquier declaración de tipo del fichero. No puedes subirlo arriba.
- **`WebApplicationFactory<T>` no usa `T` como código**, solo como pista para localizar el ensamblado
  de la aplicación y arrancarlo en memoria. Por eso basta con que el tipo sea visible; da igual que
  esté vacío.

---

## 6. El fichero completo, anotado

```csharp
using Tfg.Infrastructure;              // ← única dependencia de Api hacia Infrastructure
using Tfg.Infrastructure.Persistence;  // ← AppDbContext, solo para el seeder

var builder = WebApplication.CreateBuilder(args);   // ═══ configuración por capas + Kestrel

// ─── FASE 1: qué piezas existirán ────────────────────────────────────
builder.Services.AddControllers();                  // MVC sin vistas, enrutado por atributos
builder.Services.AddProblemDetails();               // EC-50.1: formato de error RFC 7807
builder.Services.AddOpenApi();                      // generador del documento OpenAPI
builder.Services.AddInfrastructure(builder.Configuration);  // composition root

var app = builder.Build();                          // ═══ FRONTERA: contenedor cerrado

// ─── FASE 2: qué le pasa a cada petición ─────────────────────────────
if (app.Environment.IsDevelopment())                // ASPNETCORE_ENVIRONMENT == "Development"
{
    app.MapOpenApi();                               // /openapi/v1.json, solo aquí
    using var scope = app.Services.CreateScope();   // ámbito artificial: no hay petición
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await CatalogSeeder.SeedAsync(db, CancellationToken.None);
}

app.UseExceptionHandler();     // ① la capa más externa: atrapa lo que reviente dentro
app.UseStatusCodePages();      // ② pone cuerpo a los 4xx/5xx que salgan vacíos
app.UseHttpsRedirection();     // ③ http:// → https://
                               // ④ FALTA: app.UseAuthentication()  ← ¿quién eres?
app.UseAuthorization();        // ⑤ ¿puedes? — hoy inútil sin el ④
app.MapControllers();          // ⑥ destino: los endpoints

app.Run();                     // bloquea hasta el apagado

public partial class Program;  // declaración, no instrucción: hace público el tipo generado
```

---

## 7. Autocomprobación

**1. ¿Por qué `AddOpenApi()` está fuera del `if (IsDevelopment())` pero `MapOpenApi()` está dentro?**

<details><summary>Respuesta</summary>

Son las dos fases. `AddOpenApi()` **registra** el generador en el contenedor: es un objeto en memoria
que no cuesta nada y que nadie puede alcanzar desde fuera. `MapOpenApi()` **publica un endpoint**
HTTP accesible por cualquiera que llegue al servidor. Lo que se protege es la exposición, no el
registro. Además, registrarlo siempre mantiene el contenedor idéntico en los dos entornos, lo que
evita la clase de fallo «en mi máquina funciona» que aparece cuando el grafo de servicios difiere
entre desarrollo y producción.
</details>

**2. ¿Qué pasaría exactamente si moviera `app.UseExceptionHandler()` justo antes de `app.MapControllers()`?**

<details><summary>Respuesta</summary>

Seguiría atrapando las excepciones de los controladores, que es el caso más común, así que a primera
vista parecería funcionar. Pero dejaría **fuera de su protección** a `UseStatusCodePages()` y
`UseHttpsRedirection()`: una excepción lanzada en cualquiera de esos dos escaparía sin convertirse en
`ProblemDetails`, y el cliente recibiría la página de error por defecto de Kestrel —HTML, o cuerpo
vacío en producción— en vez de `application/problem+json`. La regla general: el manejador de
excepciones va siempre el primero, porque la pipeline es una cebolla y solo protege lo que queda
*dentro* de él.
</details>

**3. Hoy `IAppDbContext` expone un único `DbSet` (`Users`) mientras que `AppDbContext` expone
dieciocho. ¿Es un descuido a medio terminar?**

<details><summary>Respuesta</summary>

No: es intencionado y refleja el estado real del proyecto. `IAppDbContext` es la superficie que
**la capa de aplicación** necesita, y hoy `Tfg.Application` no tiene todavía ningún manejador, luego
no necesita ninguna tabla. Cada `DbSet` se irá añadiendo a la interfaz cuando un caso de uso concreto
lo pida — es la aplicación práctica de **EC-10.2** («ninguna abstracción sin dos usos reales»): la
interfaz crece empujada por necesidades reales, no por simetría con la clase que la implementa. El
seeder puede usar los dieciocho porque no vive en `Application`, sino en `Infrastructure`, donde
tiene acceso legítimo al tipo concreto.
</details>

**4. ¿Podrías borrar `public partial class Program;` si decides no escribir tests de integración?**

<details><summary>Respuesta</summary>

Compilaría y arrancaría sin problema: es una declaración vacía, no tiene efecto en tiempo de
ejecución. Pero rompería `Tfg.Api.IntegrationTests`, que es uno de los tres proyectos de test del
repositorio y el sitio donde `file_structure.md` sitúa las pruebas que exige EC-60.1 (el parseo de la
cadena PHC de `Argon2PasswordHasher`, el hash de tokens de RN-SEG-02). Así que no: la línea está ahí
por un requisito real ya decidido.
</details>

---

**Siguiente:** `02-inyeccion-y-pipeline.md` — qué ocurre de verdad en `builder.Services.*` y por qué
el orden de los `app.Use*` es una decisión de diseño y no de gusto.
