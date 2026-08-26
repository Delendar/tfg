# Plan de implementación: andamiaje transversal (F0)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development
> (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use
> checkbox (`- [ ]`) syntax for tracking.

**Goal:** dejar el backend en condiciones de recibir el primer caso de uso — contrato de error,
cadena de autenticación, emisión de tokens y arnés de pruebas de integración.

**Architecture:** Clean Architecture en cuatro proyectos, con la regla de dependencias
`Api → Application → Domain` e `Infrastructure → Application`. El contrato de error nace como
`DomainException` en `Tfg.Domain` y lo traduce a `ProblemDetails` un `IExceptionHandler` en
`Tfg.Api`. El JWT lo firma `Tfg.Infrastructure` y lo valida el manejador de JWT Bearer configurado
en `Program.cs`. Las pruebas de integración arrancan la API en memoria con
`WebApplicationFactory<Program>` y **sin base de datos**.

**Tech Stack:** C# 13 / .NET 9, ASP.NET Core, EF Core 9 + Npgsql, xUnit,
`Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.IdentityModel.JsonWebTokens`.

**Spec:** [docs/superpowers/specs/2026-08-26-andamiaje-transversal-f0-design.md](/docs/superpowers/specs/2026-08-26-andamiaje-transversal-f0-design.md)

## Global Constraints

Toda tarea hereda estas restricciones. Salen de `docs/CODING_STANDARDS.md` y de
`Backend/Directory.Build.props`, y se comprueban solas en cada `dotnet build`.

- **`TreatWarningsAsErrors` está activo.** Un aviso rompe la compilación. Esto incluye `IDE0005`
  (`using` innecesario), que es **error**: no dejes ni un `using` de más.
- **Espacios de nombres con ámbito de fichero** (`namespace X;`), `IDE0161` como error. Sin llaves.
- **Sin tabulaciones. Línea de 100 columnas como máximo** (`max_line_length = 100`).
- **Identificadores en inglés, comentarios y `///` en español** (EC-10.3). Esto incluye los nombres
  de los métodos de prueba, por la enmienda E-6 de la tarea 1.
- **`///` obligatorio en todo miembro público de `Tfg.Domain` y `Tfg.Application`**: allí `CS1591`
  es error (EC-30.1). En `Tfg.Api`, `Tfg.Infrastructure` y las pruebas no lo es, pero se documenta
  igual por coherencia con el código ya escrito.
- **Un tipo público por fichero, con el mismo nombre** (EC-20.6).
- **Guardas al principio del método y siempre con llaves** (EC-50.4).
- **El código que implementa una regla de negocio la cita** (`RN-NN`) en su comentario (EC-30.4,
  EC-70.2).
- **Una sola dependencia nueva está aprobada**: `Microsoft.IdentityModel.JsonWebTokens` **8.19.2**
  en `Tfg.Infrastructure` (tarea 7). Ninguna otra, por EC-80.3.
- **Este plan escribe exactamente siete pruebas.** No añadas ni una más: EC-60.3 prohíbe que un
  agente amplíe la cobertura por iniciativa propia, y EC-60.2 prohíbe los tests de humo y los de la
  configuración fluida de EF Core.
- **Comandos de referencia** (`docs/registro-de-verificacion.md` §Compilación y prueba):
  `dotnet build tfgapp.sln` y `dotnet test`, ambos desde la raíz del repositorio.
- **Mensajes de commit en español, citando el `CU` / `RN` / tarjeta** (EC-70.4).

### Desviaciones deliberadas respecto al spec

Dos, ambas descubiertas al bajar al detalle. Están justificadas aquí y no requieren volver a tocar
el spec:

1. **`JwtOptions` se enlaza en `Program.cs`, no en `AddInfrastructure`.** El spec decía lo segundo.
   `ValidateDataAnnotations()` vive en el paquete `Microsoft.Extensions.Options.DataAnnotations`,
   que `Tfg.Infrastructure` **no** tiene y que el marco compartido de ASP.NET Core sí da a
   `Tfg.Api`. Hacerlo en `Program.cs` evita una segunda dependencia nueva y coincide con el
   «Toca: `Program.cs`, `appsettings.json`, user-secrets» de la tarjeta `INF-03`. La clase
   `JwtOptions` sigue viviendo en `Tfg.Infrastructure/Identity/`.
2. **Las tareas 6 y 7 van en el orden inverso al del spec** (`INF-05` antes que `INF-04`). El
   backlog declara que `INF-05` depende de `INF-02` e `INF-03`, no de `INF-04`, y así la prueba del
   `401` —que es la que verifica la parte más frágil, el cableado del pipeline— corre una tarea
   antes. Las dos pruebas que necesitan un token emitido se quedan en la tarea 7, con `INF-04`.

---

## Estructura de ficheros

| Fichero | Responsabilidad | Tarea |
|---|---|---|
| `docs/logica-de-negocio.md` | E-1 y E-2: condición 5 de RN-20.5 y acotación de RN-SEG-02 §3.2 | 1 |
| `docs/CODING_STANDARDS.md` | E-3 … E-7: EC-10.3, EC-40.8, EC-50.1, EC-50.5, EC-60.4 | 1 |
| `docs/file_structure.md` | E-8: dos líneas del árbol de `Backend/` | 1 |
| `Backend/src/Tfg.Api/Program.cs` | Composition root y pipeline | 2, 4, 5, 7 |
| `Backend/src/Tfg.Application/Common/Interfaces/IAppDbContext.cs` | Inventario de tablas que usa la lógica | 3 |
| `Backend/src/Tfg.Domain/Common/DomainErrorKind.cs` | Naturaleza de un fallo, en vocabulario de dominio | 4 |
| `Backend/src/Tfg.Domain/Common/DomainException.cs` | Incumplimiento de una RN | 4 |
| `Backend/src/Tfg.Api/Middleware/AppExceptionHandler.cs` | Traduce excepciones a `ProblemDetails` | 4 |
| `Backend/src/Tfg.Infrastructure/Identity/JwtOptions.cs` | Parámetros de sesión y JWT, validados al arrancar | 5 |
| `Backend/src/Tfg.Api/Middleware/JwtBearerProblemEvents.cs` | Da cuerpo al `401` y al `403` del manejador de JWT | 5 |
| `Backend/src/Tfg.Api/Controllers/DiagnosticsController.cs` | Endpoint autenticado de diagnóstico | 6 |
| `Backend/src/Tfg.Api/Controllers/WhoAmIResponse.cs` | Respuesta de ese endpoint (EC-20.6) | 6 |
| `Backend/tests/Tfg.Api.IntegrationTests/ApiFactory.cs` | Arranca la API en memoria, sin BBDD | 6 |
| `Backend/tests/Tfg.Api.IntegrationTests/WhoAmIEndpointTests.cs` | Las tres pruebas de cierre de F0 | 6, 7 |
| `Backend/src/Tfg.Application/Common/Models/IssuedRefreshToken.cs` | Secreto de refresco y su hash, juntos | 7 |
| `Backend/src/Tfg.Application/Common/Interfaces/ITokenService.cs` | Puerto de emisión de credenciales | 7 |
| `Backend/src/Tfg.Infrastructure/Identity/JwtTokenService.cs` | Firma el JWT y genera el token de refresco | 7 |
| `Backend/tests/Tfg.Api.IntegrationTests/FixedTimeProvider.cs` | Reloj fijo para probar la caducidad | 7 |
| `Backend/tests/Tfg.Api.IntegrationTests/RefreshTokenFormatTests.cs` | Las cuatro pruebas `[TEST]` de RN-SEG-02 | 7 |
| `docs/registro-de-verificacion.md` | Registro de lo ejecutado | 8 |

---

## Task 1: Las ocho enmiendas documentales (DEC-01, DEC-02)

Ningún `.cs`. Va primero por EC-70.3: si falta una regla, primero se añade al diseño.

**Files:**
- Modify: `docs/logica-de-negocio.md` (RN-20.5 y RN-SEG-02)
- Modify: `docs/CODING_STANDARDS.md` (EC-10.3, EC-40.8, EC-50.1, EC-50.5, EC-60.4)
- Modify: `docs/file_structure.md:252` y `docs/file_structure.md:260`

**Interfaces:**
- Consumes: nada.
- Produces: el vocabulario que citan todas las tareas siguientes — `DomainException`, la extensión
  `code`, los códigos `ERROR_UNAUTHENTICATED` / `ERROR_FORBIDDEN` / `ERROR_INTERNAL`, la regla
  `EC-40.8` sobre `TimeProvider` y la forma inglesa de los nombres de prueba.

- [ ] **Step 1: E-1 — condición 5 de RN-20.5**

En `docs/logica-de-negocio.md`, tras la condición 4 (línea 202-203, la que empieza por «4. Una
revocación no pisa a otra»), añade:

```markdown
5. El servidor identifica «la sesión actual» por el claim `sid` del JWT de acceso, que contiene el
   `session_id` de la familia desde la que se emitió. Los motivos `Logout` (0) y `PasswordChanged`
   (2) resuelven su alcance a partir de ese claim, sin que el cliente tenga que enviar el secreto
   del token de refresco.
```

Y en la lista de **Acciones del sistema (salidas)** de esa misma regla, como último punto antes de
**Trazabilidad**:

```markdown
- El `sid` viaja en el cuerpo del JWT, que es Base64Url y por tanto legible por el cliente. Se
  asume: es un identificador entero opaco, no permite deducir el usuario ni el número de sesiones
  ajenas, y no sirve como credencial —cualquier operación que lo use exige además un JWT con firma
  válida—. La alternativa, que el cliente enviase el secreto del token de refresco en el cierre de
  sesión y en el cambio de contraseña, lo sacaría de `lib/api-client.ts` y contradiría EC-40.7.
```

- [ ] **Step 2: E-2 — acotar RN-SEG-02 §3.2**

En `docs/logica-de-negocio.md`, líneas 680-681, sustituye:

```markdown
   2. Queda prohibido devolver al cliente el `token_id` o el `session_id`: lo único que sale del
      servidor es el secreto opaco.
```

por:

```markdown
   2. Queda prohibido devolver al cliente el `token_id`. El `session_id` viaja **únicamente** como
      claim `sid` del JWT de acceso, según la condición 5 de
      [RN-20.5](#205-revocación-de-sesión); no aparece en ningún cuerpo de respuesta ni en ninguna
      URL. Lo único que sale del servidor por el canal del refresco sigue siendo el secreto opaco.
```

- [ ] **Step 3: E-3 — EC-10.3 cubre las rutas HTTP**

En `docs/CODING_STANDARDS.md`, línea 51-52, sustituye el enunciado:

```markdown
Los nombres de tipos, métodos, variables, tablas y ficheros van en inglés. Los comentarios, los
`///` y la documentación van en español.
```

por:

```markdown
Los nombres de tipos, métodos, variables, tablas, ficheros y **segmentos de URL** van en inglés.
Los comentarios, los `///` y la documentación van en español.

Los segmentos de URL van además en `kebab-case` y en plural para las colecciones:
`/api/shopping-lists`, `/api/layouts/{id}/upvotes`.
```

Y añade al final del «Por qué» de esa regla:

```markdown
Una ruta HTTP es además un identificador público y permanente: `/api/shopping-lists` se lee igual
que la tabla `shopping_lists` y que el `ShoppingListsController` que la sirve, mientras que
`/api/listas-de-la-compra` obligaría a traducir en cada frontera. Cambiarlo con los controladores
ya escritos es cambiar otros tantos contratos públicos.
```

- [ ] **Step 4: E-5 — regla nueva EC-40.8**

En `docs/CODING_STANDARDS.md`, tras el bloque de EC-40.7 (que termina en `**Verificación:** manual.`
en la línea 399) y **antes** del `---` que precede a `## EC-50 Errores y validación`, inserta:

```markdown
### EC-40.8 La hora se obtiene de `TimeProvider`, nunca de `DateTime.UtcNow`

Todo código de `Application` e `Infrastructure` que necesite el instante actual recibe
`TimeProvider` por constructor y llama a `GetUtcNow()`.

**Por qué:** `DateTime.UtcNow` es una dependencia oculta del reloj del sistema. Con ella, probar que
una sesión caduca a los 30 días exige esperar 30 días; con `TimeProvider`, la prueba adelanta el
reloj. Lo necesitan RN-20.3, RN-20.4, RN-30.3 y RN-70.4.

**Verificación:** manual.
```

- [ ] **Step 5: E-7 — los tres códigos de transporte en EC-50.1**

En `docs/CODING_STANDARDS.md`, en la regla EC-50.1, tras el párrafo que empieza por «Formato RFC
7807», inserta:

```markdown
El código viaja en la extensión de primer nivel `code`, nunca en `type` —que RFC 7807 reserva para
un URI— ni en `title`, que es el texto legible que esta misma regla prohíbe interpretar.

Tres códigos no pertenecen a ninguna regla de negocio porque son fallos de la capa de transporte:
`ERROR_UNAUTHENTICATED` (401, falta el token o no es válido), `ERROR_FORBIDDEN` (403, identificado
pero el recurso no le pertenece) y `ERROR_INTERNAL` (500, fallo imprevisto; el cuerpo nunca incluye
la traza ni el mensaje de la excepción).
```

- [ ] **Step 6: E-4 — acotar EC-50.5**

En `docs/CODING_STANDARDS.md`, sustituye el bloque completo de EC-50.5 (líneas 441-449) por:

```markdown
### EC-50.5 Los fallos esperados de una primitiva se devuelven; los incumplimientos de una RN se lanzan

Las primitivas de `Domain` e `Infrastructure` que pueden fallar de forma normal —parseo,
verificación, conversión— exponen un patrón `TryParse` o un resultado. Referencia existente:
`Argon2PasswordHasher.TryParse`.

El incumplimiento de una `RN-NN` detectado en un manejador de `Application` se lanza como
`DomainException` con el código de la regla, y lo traduce el manejador de excepciones de EC-50.1.

**Por qué:** son dos problemas distintos. Una cadena PHC malformada es un dato que el llamante tiene
que inspeccionar, y envolverla en una excepción obliga a un `try` en el flujo normal. Un
`ERROR_LOGIN_FAILED`, en cambio, no lo inspecciona nadie: viaja intacto hasta la frontera HTTP.
Devolverlo obligaría a que cada manejador y cada controlador lo propagasen a mano, y **olvidar esa
propagación produce un 200 con un cuerpo vacío, en silencio**, mientras que olvidar una excepción
produce un 500 registrado. El coste de la excepción es irrelevante en este contexto: entre 10 y
50 µs frente a los ~50 ms que RN-SEG-01 ya gasta en Argon2id.

**Verificación:** manual.
```

- [ ] **Step 7: E-6 — nombres de prueba en inglés (EC-60.4)**

En `docs/CODING_STANDARDS.md`, sustituye el bloque de EC-60.4 (líneas 492-502) por:

```markdown
### EC-60.4 Cada test nombra en su título la regla que protege

El nombre va en inglés, como todo identificador (EC-10.3), con la forma
`Método_Escenario_ResultadoEsperado_RN_NN`. El cuerpo y los `///` siguen en español.

**Por qué:** cuando falla, el nombre debe decir qué se ha roto sin abrir el fichero.

**Verificación:** manual.

```csharp
// ✓
[Fact]
public void Hash_ProducesDistinctSaltPerPassword_RN_SEG_01() { … }
```
```

- [ ] **Step 8: E-8 — dos líneas de `file_structure.md`**

En `docs/file_structure.md`, línea 252, sustituye `# ExceptionHandlingMiddleware -> ProblemDetails`
por `# AppExceptionHandler -> ProblemDetails`; y en la línea 260, sustituye
`# WebApplicationFactory sobre PostgreSQL, y lo de Infrastructure` por
`# WebApplicationFactory; la BBDD se decide en F1 (INF-05)`.

Respeta el alineado del árbol ASCII: la columna del `#` debe quedar donde está en las líneas
vecinas.

- [ ] **Step 9: Verificar que no queda ningún enlace a la ruta vieja**

```bash
grep -rn "/Documentacion/" docs/logica-de-negocio.md docs/CODING_STANDARDS.md docs/file_structure.md
```

Esperado: sin resultados. Si aparece alguno **en una línea que hayas tocado**, corrígelo a
`/docs/...`; los de líneas ajenas se dejan (EC-80.4).

- [ ] **Step 10: Verificar que las anclas nuevas resuelven**

```bash
grep -n "205-revocación-de-sesión\|### EC-40.8\|### EC-50.5\|### EC-60.4" docs/logica-de-negocio.md docs/CODING_STANDARDS.md
```

Esperado: el enlace del paso 2 apunta al encabezado `### 20.5 Revocación de sesión`, cuyo *slug*
GFM es `205-revocación-de-sesión`; y las tres reglas nuevas o reescritas existen.

- [ ] **Step 11: Commit**

```bash
git add docs/logica-de-negocio.md docs/CODING_STANDARDS.md docs/file_structure.md
git commit -m "DEC-01 y DEC-02: la sesión actual se identifica por el claim sid, y las URL van en inglés

Ocho enmiendas que fijan los contratos que consume el andamiaje de F0.

RN-20.5 gana una condición 5: el servidor identifica la sesión actual por el
claim sid del JWT. RN-SEG-02 §3.2 se acota en consecuencia, porque hoy prohíbe
sin matices devolver el session_id al cliente.

EC-10.3 pasa a cubrir los segmentos de URL. EC-50.1 documenta los tres códigos
de transporte que no vienen de ninguna RN. EC-50.5 se acota a las primitivas,
que es lo que resuelve su choque con EC-50.1. EC-40.8 es nueva: la hora se
obtiene de TimeProvider. EC-60.4 pasa a exigir nombres de prueba en inglés,
coherente con EC-10.3."
```

---

## Task 2: `TimeProvider` inyectado (INF-06)

**Files:**
- Modify: `Backend/src/Tfg.Api/Program.cs`

**Interfaces:**
- Consumes: la regla `EC-40.8` de la tarea 1.
- Produces: `TimeProvider` resoluble por inyección de dependencias. Lo consume `JwtTokenService`
  en la tarea 7.

- [ ] **Step 1: Registrar el reloj**

En `Backend/src/Tfg.Api/Program.cs`, justo después de `builder.Services.AddProblemDetails();`,
añade:

```csharp
// EC-40.8: el reloj se inyecta. Sin esto no se puede probar la caducidad de una
// sesión (RN-20.3) sin dormir la prueba quince minutos.
builder.Services.AddSingleton(TimeProvider.System);
```

- [ ] **Step 2: Compilar**

Run: `dotnet build tfgapp.sln`
Expected: `Build succeeded`, 0 avisos, 0 errores.

- [ ] **Step 3: Commit**

```bash
git add Backend/src/Tfg.Api/Program.cs
git commit -m "INF-06: registra TimeProvider.System como singleton

EC-40.8. Sin el reloj inyectado, probar la caducidad de una sesión (RN-20.3)
exige dormir la prueba. Lo consumirá JwtTokenService en INF-04."
```

---

## Task 3: Ampliar `IAppDbContext` (INF-01)

**Files:**
- Modify: `Backend/src/Tfg.Application/Common/Interfaces/IAppDbContext.cs`

**Interfaces:**
- Consumes: nada.
- Produces: `IAppDbContext.Sessions` de tipo `DbSet<Session>` e `IAppDbContext.RefreshTokens` de
  tipo `DbSet<RefreshToken>`. Los consumen los manejadores de la épica 1, no este plan.

- [ ] **Step 1: Añadir los dos `DbSet`, y solo esos dos**

En `Backend/src/Tfg.Application/Common/Interfaces/IAppDbContext.cs`, añade el `using` y los dos
miembros nuevos tras `Users`:

```csharp
using Microsoft.EntityFrameworkCore;
using Tfg.Domain.Sessions;
using Tfg.Domain.Users;

namespace Tfg.Application.Common.Interfaces;

/// <summary>
/// Acceso a datos empleado por los casos de uso. Evita definir un repositorio
/// genérico: las consultas complejas se añaden en
/// <c>Tfg.Infrastructure/Persistence/Queries/</c>.
/// </summary>
/// <remarks>
/// Esta interfaz es el inventario de lo que la lógica de negocio toca de verdad: cada
/// épica añade los <c>DbSet</c> que consume y ninguno más. <c>AppDbContext</c> expone
/// las dieciocho tablas; aquí solo aparecen las que alguien usa.
/// </remarks>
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

**No toques `AppDbContext`.** Ya expone `Sessions` y `RefreshTokens` con esos nombres y esos tipos
exactos, así que la implementación de la interfaz sigue siendo válida sin un solo cambio. El
`dotnet build` del paso siguiente es precisamente la comprobación de eso.

- [ ] **Step 2: Compilar**

Run: `dotnet build tfgapp.sln`
Expected: `Build succeeded`, 0 avisos, 0 errores. Si `AppDbContext` no implementase la interfaz,
el error sería `CS0535` y aparecería aquí.

- [ ] **Step 3: Commit**

```bash
git add Backend/src/Tfg.Application/Common/Interfaces/IAppDbContext.cs
git commit -m "INF-01: IAppDbContext expone sessions y refresh_tokens

Solo esos dos, los que consumirá la épica de cuenta y sesión. AppDbContext ya
los declaraba con el mismo nombre y tipo, así que la implementación no cambia."
```

---

## Task 4: El contrato de error (INF-02)

**Files:**
- Create: `Backend/src/Tfg.Domain/Common/DomainErrorKind.cs`
- Create: `Backend/src/Tfg.Domain/Common/DomainException.cs`
- Create: `Backend/src/Tfg.Api/Middleware/AppExceptionHandler.cs`
- Modify: `Backend/src/Tfg.Api/Program.cs`

**Interfaces:**
- Consumes: la extensión `code` y el código `ERROR_INTERNAL` de la enmienda E-7 (tarea 1).
- Produces:
  - `Tfg.Domain.Common.DomainErrorKind`, enum con `Validation`, `Unauthenticated`, `Forbidden`,
    `NotFound`, `Conflict`.
  - `Tfg.Domain.Common.DomainException(DomainErrorKind kind, string code)`, con propiedades
    `Kind` (`DomainErrorKind`) y `Code` (`string`).
  - `Tfg.Api.Middleware.AppExceptionHandler`, registrado con `AddExceptionHandler<>()`.

**Sin pruebas.** EC-60.1 obliga a probar en tres sitios y este no es ninguno; EC-60.3 prohíbe
añadirlas por iniciativa propia. Lo verifica de punta a punta la prueba del `401` de la tarea 6.

- [ ] **Step 1: Crear `DomainErrorKind`**

Crea `Backend/src/Tfg.Domain/Common/DomainErrorKind.cs` (el directorio `Common/` no existe todavía):

```csharp
namespace Tfg.Domain.Common;

/// <summary>
/// Naturaleza de un incumplimiento de regla de negocio, expresada en vocabulario de
/// dominio y no de HTTP. La frontera de la API la traduce a un código de estado (EC-50.1).
/// </summary>
/// <remarks>
/// Es un enumerado cerrado a propósito: la tabla de traducción a códigos de estado queda
/// acotada por sus valores y no crece al añadir reglas de negocio nuevas.
/// </remarks>
public enum DomainErrorKind
{
    /// <summary>Un dato de entrada no cumple su regla de formato o de presencia.</summary>
    Validation,

    /// <summary>Credenciales ausentes, inválidas o caducadas.</summary>
    Unauthenticated,

    /// <summary>Identificado, pero el recurso no le pertenece.</summary>
    Forbidden,

    /// <summary>El recurso referenciado no existe.</summary>
    NotFound,

    /// <summary>Choca con un dato ya presente: unicidad o estado incompatible.</summary>
    Conflict,
}
```

- [ ] **Step 2: Crear `DomainException`**

Crea `Backend/src/Tfg.Domain/Common/DomainException.cs`:

```csharp
namespace Tfg.Domain.Common;

/// <summary>
/// Incumplimiento de una regla de negocio detectado en un manejador de caso de uso
/// (EC-50.5). Su <see cref="Code"/> es el que la regla define, y viaja intacto hasta
/// el cuerpo de la respuesta (EC-50.1).
/// </summary>
/// <remarks>
/// No lleva el código de estado HTTP: <c>Tfg.Domain</c> no conoce ASP.NET Core (EC-40.1).
/// Lleva la naturaleza del fallo en <see cref="Kind"/>, y quien la traduce es
/// <c>Tfg.Api.Middleware.AppExceptionHandler</c>.
/// </remarks>
/// <param name="kind">Naturaleza del fallo.</param>
/// <param name="code">Código de la regla incumplida, p. ej. <c>ERROR_LOGIN_FAILED</c>.</param>
public sealed class DomainException(DomainErrorKind kind, string code) : Exception(code)
{
    /// <summary>Naturaleza del fallo; determina el código de estado en la frontera.</summary>
    public DomainErrorKind Kind { get; } = kind;

    /// <summary>Código de la regla incumplida, tal como lo define su <c>RN-NN</c>.</summary>
    public string Code { get; } = code;
}
```

> Si la compilación se queja con **CA1032** («Implement standard exception constructors»), no
> añadas los constructores estándar: una `DomainException` sin código de error no tiene sentido.
> Suprímela para este tipo con un `[SuppressMessage]` y la justificación en una frase, o añade
> `dotnet_diagnostic.CA1032.severity = none` al bloque de `Tfg.Domain` de `.editorconfig`. Anota
> cuál de las dos elegiste, porque va al registro de verificación de la tarea 8.

- [ ] **Step 3: Crear `AppExceptionHandler`**

Crea `Backend/src/Tfg.Api/Middleware/AppExceptionHandler.cs` (el directorio `Middleware/` no existe
todavía):

```csharp
using Microsoft.AspNetCore.Diagnostics;
using Tfg.Domain.Common;

namespace Tfg.Api.Middleware;

/// <summary>
/// Traduce toda excepción no controlada al formato de error de EC-50.1.
/// </summary>
/// <remarks>
/// Lo activa el <c>app.UseExceptionHandler()</c> que ya estaba en <c>Program.cs</c>, que
/// hasta ahora no tenía a quién llamar. Escribe por <see cref="IProblemDetailsService"/>,
/// el mismo que usan los eventos de JWT Bearer, para que todos los errores de la API
/// tengan una sola forma vengan de donde vengan.
/// </remarks>
/// <param name="problemDetailsService">Escritor compartido del cuerpo de error.</param>
/// <param name="logger">Registro; EC-50.2 prohíbe tragarse una excepción en silencio.</param>
public sealed class AppExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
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
            logger.LogError(exception, "Excepción no prevista; se responde {Code}", code);
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = statusCode,
                Extensions = { ["code"] = code },
            },
        });
    }

    /// <summary>
    /// Código de estado y código de error de EC-50.1 que corresponden a la excepción.
    /// </summary>
    private static (int StatusCode, string Code) Describe(Exception exception)
    {
        if (exception is not DomainException domainException)
        {
            // Nada del mensaje ni de la traza de una excepción imprevista sale al cliente.
            return (StatusCodes.Status500InternalServerError, "ERROR_INTERNAL");
        }

        var statusCode = domainException.Kind switch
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

- [ ] **Step 4: Registrarlo en `Program.cs`**

Añade el `using Tfg.Api.Middleware;` a la cabecera de `Backend/src/Tfg.Api/Program.cs` y, justo
después de `builder.Services.AddProblemDetails();`, la línea de registro:

```csharp
// El UseExceptionHandler() de más abajo ya estaba en el pipeline, pero sin ningún
// manejador registrado no tenía a quién llamar (EC-50.1).
builder.Services.AddExceptionHandler<AppExceptionHandler>();
```

- [ ] **Step 5: Compilar**

Run: `dotnet build tfgapp.sln`
Expected: `Build succeeded`, 0 avisos, 0 errores.

- [ ] **Step 6: Comprobar que `Tfg.Domain` sigue sin infraestructura**

```bash
grep -rn "Microsoft.AspNetCore\|EntityFrameworkCore" Backend/src/Tfg.Domain --include=*.cs
```

Expected: sin resultados. Es la comprobación de EC-40.1, y la razón de que `DomainException` no
lleve el código de estado.

- [ ] **Step 7: Commit**

```bash
git add Backend/src/Tfg.Domain/Common Backend/src/Tfg.Api/Middleware Backend/src/Tfg.Api/Program.cs
git commit -m "INF-02: contrato de error con DomainException y AppExceptionHandler

EC-50.1 y EC-50.5. DomainException lleva la naturaleza del fallo, no el código de
estado: Tfg.Domain no conoce ASP.NET Core (EC-40.1). La traducción vive en la
frontera y queda acotada por DomainErrorKind, así que no crece al añadir reglas.

Las excepciones imprevistas dan 500 sin filtrar traza ni mensaje, y se registran
a nivel Error; las de dominio, a Information, porque son tráfico normal."
```

---

## Task 5: La cadena de autenticación (INF-03)

Arregla el fallo latente del repositorio: hoy `UseAuthorization()` está en el pipeline y
`UseAuthentication()` no.

**Files:**
- Create: `Backend/src/Tfg.Infrastructure/Identity/JwtOptions.cs`
- Create: `Backend/src/Tfg.Api/Middleware/JwtBearerProblemEvents.cs`
- Modify: `Backend/src/Tfg.Api/appsettings.json`
- Modify: `Backend/src/Tfg.Api/Program.cs`

**Interfaces:**
- Consumes: `IProblemDetailsService` (ya lo usa `AppExceptionHandler`, tarea 4); los códigos
  `ERROR_UNAUTHENTICATED` y `ERROR_FORBIDDEN` de la enmienda E-7 (tarea 1).
- Produces:
  - `Tfg.Infrastructure.Identity.JwtOptions`, con `SectionName` (`const string` = `"Jwt"`),
    `Secret`, `Issuer`, `Audience` (`string`) y `AccessTokenMinutes`, `RefreshTokenDays`,
    `SessionDays` (`int`). Lo consume `JwtTokenService` en la tarea 7 y lo resuelven las pruebas
    por `IOptions<JwtOptions>`.
  - `Tfg.Api.Middleware.JwtBearerProblemEvents.Create()`, que devuelve `JwtBearerEvents`.
  - El esquema `JwtBearerDefaults.AuthenticationScheme` registrado y `app.UseAuthentication()` en
    el pipeline.

- [ ] **Step 1: Añadir `SessionDays` a `appsettings.json`**

En `Backend/src/Tfg.Api/appsettings.json`, la sección `Jwt` pasa a:

```json
  "Jwt": {
    "Issuer": "tfg-api",
    "Audience": "tfg-web",
    "AccessTokenMinutes": 15,
    "RefreshTokenDays": 7,
    "SessionDays": 30
  }
```

`SessionDays` es el tope absoluto de la familia de sesión (RN-20.3, condición 2), que hasta ahora no
estaba en la configuración. `Jwt:Secret` **no** se escribe aquí: vive en los user-secrets.

- [ ] **Step 2: Crear `JwtOptions`**

Crea `Backend/src/Tfg.Infrastructure/Identity/JwtOptions.cs`:

```csharp
using System.ComponentModel.DataAnnotations;

namespace Tfg.Infrastructure.Identity;

/// <summary>
/// Parámetros de la sesión y del JWT de acceso, enlazados desde la sección <c>Jwt</c>
/// de la configuración (RN-20.3, RN-SEG-02).
/// </summary>
/// <remarks>
/// Se validan al arrancar, con <c>ValidateOnStart()</c>: si falta el secreto o es demasiado
/// corto, la aplicación no llega a atender ninguna petición. Es deliberado, porque una clave
/// corta hace fallar a <c>SymmetricSecurityKey</c> en la primera petición autenticada, con un
/// mensaje que no menciona la configuración por ninguna parte.
/// </remarks>
public sealed class JwtOptions
{
    /// <summary>Nombre de la sección de configuración que se enlaza a este tipo.</summary>
    public const string SectionName = "Jwt";

    /// <summary>
    /// Clave de firma HMAC-SHA256. Solo en user-secrets o en variable de entorno, nunca en
    /// <c>appsettings.json</c>. HMAC-SHA256 exige una clave de 256 bits: de ahí el mínimo
    /// de 32 caracteres.
    /// </summary>
    [Required]
    [MinLength(32)]
    public string Secret { get; init; } = string.Empty;

    /// <summary>Emisor: se escribe en el claim <c>iss</c> y se valida al recibir.</summary>
    [Required]
    public string Issuer { get; init; } = string.Empty;

    /// <summary>Audiencia: se escribe en el claim <c>aud</c> y se valida al recibir.</summary>
    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Vida del JWT de acceso, en minutos (RN-20.3, condición 1).</summary>
    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; } = 15;

    /// <summary>Vida deslizante del token de refresco, en días (RN-20.3, condición 3).</summary>
    [Range(1, 30)]
    public int RefreshTokenDays { get; init; } = 7;

    /// <summary>Tope absoluto de la familia de sesión, en días (RN-20.3, condición 2).</summary>
    [Range(1, 365)]
    public int SessionDays { get; init; } = 30;
}
```

- [ ] **Step 3: Crear `JwtBearerProblemEvents`**

Crea `Backend/src/Tfg.Api/Middleware/JwtBearerProblemEvents.cs`:

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Tfg.Api.Middleware;

/// <summary>
/// Hace que el 401 y el 403 del manejador de JWT Bearer salgan con el mismo cuerpo
/// <c>ProblemDetails</c> que el resto de errores de la API (EC-50.1).
/// </summary>
/// <remarks>
/// Sin esto, el reto de autenticación devuelve un 401 con el cuerpo vacío. El cliente
/// necesita la extensión <c>code</c> para distinguir «el token caducó, refresca» de «este
/// 401 es definitivo», que es la decisión que EC-40.7 confina a <c>lib/api-client.ts</c>.
/// </remarks>
public static class JwtBearerProblemEvents
{
    /// <summary>Construye los eventos que dan cuerpo a las respuestas de error.</summary>
    public static JwtBearerEvents Create() => new()
    {
        OnChallenge = async context =>
        {
            // Corta el reto por omisión, que escribiría un 401 sin cuerpo.
            context.HandleResponse();

            await WriteAsync(
                context.HttpContext,
                StatusCodes.Status401Unauthorized,
                "ERROR_UNAUTHENTICATED");
        },

        OnForbidden = context => WriteAsync(
            context.HttpContext,
            StatusCodes.Status403Forbidden,
            "ERROR_FORBIDDEN"),
    };

    /// <summary>Escribe el <c>ProblemDetails</c> por el servicio compartido.</summary>
    /// <param name="httpContext">Contexto de la petición en curso.</param>
    /// <param name="statusCode">Código de estado de la respuesta.</param>
    /// <param name="code">Código de error de EC-50.1 que va en la extensión <c>code</c>.</param>
    private static async Task WriteAsync(HttpContext httpContext, int statusCode, string code)
    {
        var problemDetailsService = httpContext.RequestServices
            .GetRequiredService<IProblemDetailsService>();

        httpContext.Response.StatusCode = statusCode;

        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = statusCode,
                Extensions = { ["code"] = code },
            },
        });
    }
}
```

- [ ] **Step 4: Cablear la autenticación en `Program.cs`**

La cabecera de `Backend/src/Tfg.Api/Program.cs` queda así (los tres primeros `using` son nuevos, más
`Tfg.Infrastructure.Identity`):

```csharp
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Tfg.Api.Middleware;
using Tfg.Infrastructure;
using Tfg.Infrastructure.Identity;
using Tfg.Infrastructure.Persistence;
```

Y antes de `builder.Services.AddInfrastructure(builder.Configuration);` añade el bloque de
autenticación:

```csharp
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
```

- [ ] **Step 5: Añadir `UseAuthentication()` al pipeline**

En el mismo fichero, sustituye el bloque del `TODO`:

```csharp
// TODO: AddAuthentication().AddJwtBearer(...) + app.UseAuthentication() al
// implementar CU-02 (inicio de sesión) y los tokens de refresco.
app.UseAuthorization();
```

por:

```csharp
// El orden importa y no es intercambiable: UseAuthorization() sin UseAuthentication()
// delante devuelve 401 a todo, con token válido y sin ningún mensaje que oriente.
app.UseAuthentication();
app.UseAuthorization();
```

- [ ] **Step 6: Compilar**

Run: `dotnet build tfgapp.sln`
Expected: `Build succeeded`, 0 avisos, 0 errores.

- [ ] **Step 7: Comprobar que la aplicación no arranca sin secreto**

Run:

```bash
dotnet run --project Backend/src/Tfg.Api --no-build -- --Jwt:Secret=""
```

Expected: la aplicación **falla al arrancar** con una `OptionsValidationException` que menciona el
campo `Secret`. Es la comprobación de `ValidateOnStart()`. Detén el proceso si quedara vivo.

> Si tu user-secret de `Jwt:Secret` tiene menos de 32 caracteres, este arranque fallará también en
> el caso normal. Es correcto: renuévalo con
> `dotnet user-secrets set "Jwt:Secret" "<32+ caracteres>" --project Backend/src/Tfg.Api`.

- [ ] **Step 8: Commit**

```bash
git add Backend/src/Tfg.Infrastructure/Identity/JwtOptions.cs \
        Backend/src/Tfg.Api/Middleware/JwtBearerProblemEvents.cs \
        Backend/src/Tfg.Api/appsettings.json \
        Backend/src/Tfg.Api/Program.cs
git commit -m "INF-03: cadena de autenticación JWT, con UseAuthentication en el pipeline

Arregla el fallo latente del repositorio: UseAuthorization() llevaba tiempo solo, y
en cuanto existiera un [Authorize] habría devuelto 401 a todo, con token válido.

ClockSkew a cero, porque los cinco minutos por omisión harían que un token de quince
valiese veinte. MapInboundClaims a false, para que 'sub' y 'sid' se lean por su
nombre (RN-20.5, condición 5).

JwtOptions se valida al arrancar: sin Jwt:Secret la aplicación no levanta. Y el 401
del reto lleva cuerpo ProblemDetails con extensión code, que es lo que el cliente
necesita para decidir si refresca (EC-50.1, EC-40.7)."
```

---

## Task 6: Arnés de pruebas, endpoint de diagnóstico y la prueba del 401 (INF-05)

**Files:**
- Create: `Backend/src/Tfg.Api/Controllers/DiagnosticsController.cs`
- Create: `Backend/src/Tfg.Api/Controllers/WhoAmIResponse.cs`
- Create: `Backend/tests/Tfg.Api.IntegrationTests/ApiFactory.cs`
- Create: `Backend/tests/Tfg.Api.IntegrationTests/WhoAmIEndpointTests.cs`

**Interfaces:**
- Consumes: `AppExceptionHandler` (tarea 4); `JwtBearerProblemEvents` y `app.UseAuthentication()`
  (tarea 5).
- Produces:
  - `GET /api/diagnostics/whoami`, que responde `WhoAmIResponse(string? Sub, string? Sid)`
    serializado como `{"sub": …, "sid": …}`.
  - `Tfg.Api.IntegrationTests.ApiFactory`, con la constante pública `JwtSecret`. La tarea 7 la
    reutiliza.

- [ ] **Step 1: Escribir la prueba que falla**

Crea `Backend/tests/Tfg.Api.IntegrationTests/WhoAmIEndpointTests.cs`:

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tfg.Api.IntegrationTests;

/// <summary>
/// Pruebas de la cadena de autenticación de punta a punta, sobre el endpoint de
/// diagnóstico <c>GET /api/diagnostics/whoami</c>.
/// </summary>
/// <param name="factory">Arranque de la API en memoria, compartido por la clase.</param>
public sealed class WhoAmIEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>
    /// Sin token, el reto de JWT Bearer debe devolver 401 con cuerpo, no un 401 vacío
    /// (EC-50.1). Es también la prueba de que UseAuthentication() está en el pipeline.
    /// </summary>
    [Fact]
    public async Task WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(
            new Uri("/api/diagnostics/whoami", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(401, problem.GetProperty("status").GetInt32());
        Assert.Equal("ERROR_UNAUTHENTICATED", problem.GetProperty("code").GetString());
    }
}
```

- [ ] **Step 2: Ejecutar la prueba y verificar que falla**

Run: `dotnet test --filter WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1`
Expected: **error de compilación** `CS0246`, porque `ApiFactory` no existe todavía.

- [ ] **Step 3: Crear la factoría**

Crea `Backend/tests/Tfg.Api.IntegrationTests/ApiFactory.cs`:

```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Tfg.Api.IntegrationTests;

/// <summary>
/// Arranca la API en memoria para las pruebas de integración.
/// </summary>
/// <remarks>
/// Fuerza el entorno a <c>Testing</c> para que no se ejecute el bloque de
/// <c>IsDevelopment()</c> de <c>Program.cs</c>, que siembra el catálogo y sí exigiría una
/// base de datos. La cadena de conexión es sintética a propósito: EF Core no abre la
/// conexión hasta la primera consulta, y ninguna prueba de F0 hace ninguna. Contra qué
/// base de datos correrán las pruebas se decide en F1, con CU-01, que es la primera
/// tarjeta que necesita escribir filas.
/// </remarks>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Secreto de firma de las pruebas. Treinta y tres caracteres: JwtOptions exige 32.
    /// </summary>
    public const string JwtSecret = "clave-de-pruebas-de-32-caracteres";

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=localhost;Database=tfg_sin_uso;Username=tfg;Password=tfg",
                ["Jwt:Secret"] = JwtSecret,
            }));
    }
}
```

- [ ] **Step 4: Ejecutar la prueba y verificar que sigue fallando, ahora por el motivo bueno**

Run: `dotnet test --filter WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1`
Expected: **FAIL** con `404 NotFound` en vez de `401 Unauthorized`. El endpoint todavía no existe,
así que no hay nada que exija autenticación.

- [ ] **Step 5: Crear la respuesta del endpoint**

Crea `Backend/src/Tfg.Api/Controllers/WhoAmIResponse.cs` (fichero propio, por EC-20.6):

```csharp
namespace Tfg.Api.Controllers;

/// <summary>Identidad que el servidor lee del JWT presentado.</summary>
/// <param name="Sub">Identificador del usuario; claim <c>sub</c>.</param>
/// <param name="Sid">Identificador de la sesión; claim <c>sid</c> (RN-20.5, condición 5).</param>
public sealed record WhoAmIResponse(string? Sub, string? Sid);
```

- [ ] **Step 6: Crear el controlador**

Crea `Backend/src/Tfg.Api/Controllers/DiagnosticsController.cs`:

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Tfg.Api.Controllers;

/// <summary>
/// Diagnóstico de la cadena de autenticación. No implementa ningún caso de uso: sirve
/// para comprobar de punta a punta que la emisión y la validación de tokens casan, en
/// las pruebas y en un despliegue.
/// </summary>
[ApiController]
[Route("api/diagnostics")]
public sealed class DiagnosticsController : ControllerBase
{
    /// <summary>Devuelve los claims de identidad del token presentado.</summary>
    /// <returns>El <c>sub</c> y el <c>sid</c> leídos del JWT (RN-20.5, condición 5).</returns>
    [HttpGet("whoami")]
    [Authorize]
    public IActionResult WhoAmI() =>
        Ok(new WhoAmIResponse(User.FindFirstValue("sub"), User.FindFirstValue("sid")));
}
```

La ruta va en inglés y en `kebab-case`, según EC-10.3 tras la enmienda E-3.

- [ ] **Step 7: Ejecutar la prueba y verificar que pasa**

Run: `dotnet test --filter WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1`
Expected: **PASS**, 1 prueba superada.

> Si falla con `307 TemporaryRedirect`, es `app.UseHttpsRedirection()` actuando. La salida es crear
> el cliente con `factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new
> Uri("https://localhost") })`. Anótalo si lo necesitas: va al registro de la tarea 8.
>
> Si falla porque el cuerpo viene sin la propiedad `code`, revisa que `bearer.Events =
> JwtBearerProblemEvents.Create();` está en el `Configure` de la tarea 5: significaría que está
> respondiendo el `UseStatusCodePages()` genérico y no nuestro `OnChallenge`.

- [ ] **Step 8: Compilar la solución entera**

Run: `dotnet build tfgapp.sln`
Expected: `Build succeeded`, 0 avisos, 0 errores.

- [ ] **Step 9: Commit**

```bash
git add Backend/src/Tfg.Api/Controllers Backend/tests/Tfg.Api.IntegrationTests
git commit -m "INF-05: arnés de pruebas de integración y endpoint de diagnóstico

WebApplicationFactory<Program> sobre el entorno Testing, que deja fuera el
CatalogSeeder. La cadena de conexión es sintética: EF Core no conecta hasta la
primera consulta y ninguna prueba de F0 hace ninguna. Contra qué base de datos
correrán se decide en F1, con CU-01.

La primera prueba verde comprueba que un 401 sin token llega con cuerpo
ProblemDetails y extensión code, no vacío (EC-50.1)."
```

---

## Task 7: Emisión de tokens y las seis pruebas restantes (INF-04)

**Files:**
- Modify: `Backend/src/Tfg.Infrastructure/Tfg.Infrastructure.csproj`
- Create: `Backend/src/Tfg.Application/Common/Models/IssuedRefreshToken.cs`
- Create: `Backend/src/Tfg.Application/Common/Interfaces/ITokenService.cs`
- Create: `Backend/src/Tfg.Infrastructure/Identity/JwtTokenService.cs`
- Modify: `Backend/src/Tfg.Infrastructure/DependencyInjection.cs`
- Create: `Backend/tests/Tfg.Api.IntegrationTests/FixedTimeProvider.cs`
- Create: `Backend/tests/Tfg.Api.IntegrationTests/RefreshTokenFormatTests.cs`
- Modify: `Backend/tests/Tfg.Api.IntegrationTests/WhoAmIEndpointTests.cs`

**Interfaces:**
- Consumes: `JwtOptions` y el esquema de JWT Bearer (tarea 5); `TimeProvider` (tarea 2);
  `ApiFactory.JwtSecret` y el endpoint `whoami` (tarea 6); `Session` de
  `Tfg.Domain.Sessions`, con propiedades `SessionId` y `UserId` de tipo `int`.
- Produces:
  - `Tfg.Application.Common.Models.IssuedRefreshToken(string Secret, string Hash)`, un
    `readonly record struct`.
  - `Tfg.Application.Common.Interfaces.ITokenService`, con
    `string CreateAccessToken(Session session)`, `IssuedRefreshToken CreateRefreshToken()` y
    `string HashRefreshToken(string secret)`.
  - `Tfg.Infrastructure.Identity.JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock)`,
    registrado como singleton de `ITokenService`. Lo consumirá el manejador de CU-02, en F1.

- [ ] **Step 1: Añadir la dependencia aprobada**

En `Backend/src/Tfg.Infrastructure/Tfg.Infrastructure.csproj`, dentro del `ItemGroup` de
`PackageReference`, en orden alfabético (entre `Konscious...` y `Microsoft.Extensions...`):

```xml
    <PackageReference Include="Microsoft.IdentityModel.JsonWebTokens" Version="8.19.2" />
```

Es la única dependencia nueva aprobada de este plan (EC-80.3). La versión **8.19.2** es la que ya
resuelve `Microsoft.AspNetCore.Authentication.JwtBearer 9.0.18` de forma transitiva, de modo que no
entra código nuevo en la solución y no quedan dos árboles de `Microsoft.IdentityModel`. Arrastra
`Microsoft.IdentityModel.Tokens`, de donde salen `SymmetricSecurityKey` y `SigningCredentials`.

- [ ] **Step 2: Escribir las cuatro pruebas de formato que fallan**

Crea `Backend/tests/Tfg.Api.IntegrationTests/RefreshTokenFormatTests.cs`:

```csharp
using Microsoft.Extensions.Options;
using Tfg.Infrastructure.Identity;

namespace Tfg.Api.IntegrationTests;

/// <summary>
/// Formato del token de refresco. Obligatorias por EC-60.1 punto 3: serialización de un
/// formato externo. Viven aquí porque no hay proyecto de pruebas de Tfg.Infrastructure y
/// EC-60.1 manda su código a este.
/// </summary>
public sealed class RefreshTokenFormatTests
{
    /// <summary>RN-SEG-02 §1: 32 bytes de un CSPRNG en Base64Url dan 43 caracteres.</summary>
    [Fact]
    public void CreateRefreshToken_ProducesA43CharBase64UrlSecret_RN_SEG_02()
    {
        var issued = CreateService().CreateRefreshToken();

        Assert.Equal(43, issued.Secret.Length);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", issued.Secret);
    }

    /// <summary>RN-SEG-02 §2.1: SHA-256 en hexadecimal minúsculo, 64 caracteres exactos.</summary>
    [Fact]
    public void CreateRefreshToken_ProducesA64CharLowercaseHexHash_RN_SEG_02()
    {
        var issued = CreateService().CreateRefreshToken();

        Assert.Equal(64, issued.Hash.Length);
        Assert.Matches("^[0-9a-f]{64}$", issued.Hash);
    }

    /// <summary>
    /// RN-SEG-02 §2.1 y RN-20.4 condición 1: lo que se hashea es la cadena Base64Url que
    /// recibe el cliente, no los bytes crudos. Si emisión y canje discrepasen en esto,
    /// ningún refresco casaría jamás y el síntoma no apuntaría a la causa.
    /// </summary>
    [Fact]
    public void HashRefreshToken_MatchesTheHashOfTheIssuedSecret_RN_SEG_02()
    {
        var service = CreateService();

        var issued = service.CreateRefreshToken();

        Assert.Equal(issued.Hash, service.HashRefreshToken(issued.Secret));
    }

    /// <summary>RN-SEG-02 §1.3: cada emisión genera un secreto nuevo.</summary>
    [Fact]
    public void CreateRefreshToken_NeverRepeatsTheSecret_RN_SEG_02()
    {
        var service = CreateService();

        var first = service.CreateRefreshToken();
        var second = service.CreateRefreshToken();

        Assert.NotEqual(first.Secret, second.Secret);
        Assert.NotEqual(first.Hash, second.Hash);
    }

    /// <summary>Servicio con opciones mínimas: el token de refresco no usa ni emisor ni vidas.</summary>
    private static JwtTokenService CreateService() => new(
        Options.Create(new JwtOptions
        {
            Secret = ApiFactory.JwtSecret,
            Issuer = "tfg-api",
            Audience = "tfg-web",
        }),
        TimeProvider.System);
}
```

- [ ] **Step 3: Ejecutar y verificar que fallan**

Run: `dotnet test --filter RefreshTokenFormatTests`
Expected: **error de compilación** `CS0246`, porque `JwtTokenService` no existe todavía.

- [ ] **Step 4: Crear `IssuedRefreshToken`**

Crea `Backend/src/Tfg.Application/Common/Models/IssuedRefreshToken.cs` (el directorio `Models/` no
existe todavía):

```csharp
namespace Tfg.Application.Common.Models;

/// <summary>
/// Token de refresco recién emitido: el secreto que se entrega al cliente una sola vez y
/// el hash que se persiste (RN-SEG-02).
/// </summary>
/// <param name="Secret">
/// 32 bytes de un CSPRNG codificados en Base64Url, 43 caracteres. Es lo único que sale del
/// servidor por este canal.
/// </param>
/// <param name="Hash">
/// SHA-256 del secreto en hexadecimal minúsculo, 64 caracteres. Va a
/// <c>refresh_tokens.token_hash</c>.
/// </param>
/// <remarks>
/// Los dos valores viajan juntos, y no en dos llamadas separadas, para que sea imposible
/// almacenar el hash de un secreto distinto del que se envió.
/// </remarks>
public readonly record struct IssuedRefreshToken(string Secret, string Hash);
```

- [ ] **Step 5: Crear el puerto `ITokenService`**

Crea `Backend/src/Tfg.Application/Common/Interfaces/ITokenService.cs`:

```csharp
using Tfg.Application.Common.Models;
using Tfg.Domain.Sessions;

namespace Tfg.Application.Common.Interfaces;

/// <summary>
/// Puerto de emisión de las credenciales de una sesión. La implementación reside en
/// <c>Tfg.Infrastructure.Identity</c> y cumple RN-20.3 y RN-SEG-02.
/// </summary>
/// <remarks>
/// No escribe en base de datos: las filas de <c>sessions</c> y de <c>refresh_tokens</c> las
/// crea el manejador del caso de uso a través de <see cref="IAppDbContext"/>. Aquí solo hay
/// criptografía, lo que deja el puerto probable sin base de datos y sin dobles.
/// </remarks>
public interface ITokenService
{
    /// <summary>
    /// Emite el JWT de acceso de una sesión, con los claims <c>sub</c> y <c>sid</c>
    /// (RN-20.3 condición 1; RN-20.5 condición 5).
    /// </summary>
    /// <param name="session">Familia de sesión ya persistida, con su identificador asignado.</param>
    /// <returns>El JWT firmado, listo para la cabecera <c>Authorization</c>.</returns>
    string CreateAccessToken(Session session);

    /// <summary>Genera un secreto de refresco nuevo junto con su hash (RN-SEG-02).</summary>
    /// <returns>El par secreto-hash, que nunca se separa.</returns>
    IssuedRefreshToken CreateRefreshToken();

    /// <summary>
    /// Calcula el hash de un secreto presentado por el cliente, para localizar su fila en
    /// <c>refresh_tokens</c> (RN-20.4, condición 1).
    /// </summary>
    /// <param name="secret">Secreto en Base64Url, tal como lo envió el cliente.</param>
    /// <returns>SHA-256 en hexadecimal minúsculo, 64 caracteres.</returns>
    string HashRefreshToken(string secret);
}
```

- [ ] **Step 6: Implementar `JwtTokenService`**

Crea `Backend/src/Tfg.Infrastructure/Identity/JwtTokenService.cs`:

```csharp
using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Tfg.Application.Common.Interfaces;
using Tfg.Application.Common.Models;
using Tfg.Domain.Sessions;

namespace Tfg.Infrastructure.Identity;

/// <summary>
/// Implementación de <see cref="ITokenService"/> con HMAC-SHA256 para el JWT y SHA-256
/// para el token de refresco, conforme a RN-20.3 y RN-SEG-02.
/// </summary>
/// <remarks>
/// El hash del token de refresco se calcula sobre la <b>cadena Base64Url</b> que recibe el
/// cliente, no sobre los 32 bytes crudos. Es lo que exige RN-20.4 condición 1: en el canje
/// llega una cadena, no bytes. Si la emisión hasheara los bytes, ningún refresco casaría
/// nunca y el síntoma —ERROR_REFRESH_FAILED siempre, con la tabla aparentemente correcta—
/// no apuntaría a la causa por ninguna parte.
///
/// El hash es rápido y sin salt a propósito: la columna es la clave de búsqueda y tiene
/// índice UNIQUE, de modo que tiene que ser determinista. RN-SEG-02 explica por qué aquí
/// no se usa Argon2id, a diferencia de las contraseñas (RN-SEG-01).
/// </remarks>
/// <param name="options">Parámetros de sesión y JWT, validados al arrancar.</param>
/// <param name="clock">Reloj inyectado (EC-40.8).</param>
public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock)
    : ITokenService
{
    /// <summary>Tamaño del secreto en bytes. RN-SEG-02 §1.1.</summary>
    private const int SecretSize = 32;

    /// <summary>El manejador no guarda estado y es seguro entre hilos.</summary>
    private static readonly JsonWebTokenHandler Handler = new();

    private readonly JwtOptions _options = options.Value;

    /// <inheritdoc />
    public string CreateAccessToken(Session session)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,

            // RN-20.3, condición 1: el JWT de acceso caduca a los quince minutos y no
            // se persiste; se verifica por firma.
            Expires = now.AddMinutes(_options.AccessTokenMinutes),

            Claims = new Dictionary<string, object>
            {
                ["sub"] = session.UserId.ToString(CultureInfo.InvariantCulture),

                // RN-20.5, condición 5: identifica «la sesión actual» para CU-03 y CU-04.
                ["sid"] = session.SessionId.ToString(CultureInfo.InvariantCulture),
            },

            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        };

        return Handler.CreateToken(descriptor);
    }

    /// <inheritdoc />
    public IssuedRefreshToken CreateRefreshToken()
    {
        var secret = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(SecretSize));

        return new IssuedRefreshToken(secret, HashRefreshToken(secret));
    }

    /// <inheritdoc />
    public string HashRefreshToken(string secret)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
    }
}
```

- [ ] **Step 7: Registrar el servicio**

En `Backend/src/Tfg.Infrastructure/DependencyInjection.cs`, junto al registro del hasher:

```csharp
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
```

Singleton, igual que el hasher: no guarda estado propio y sus dos dependencias
—`IOptions<JwtOptions>` y `TimeProvider`— también son singleton.

- [ ] **Step 8: Ejecutar las cuatro pruebas de formato y verificar que pasan**

Run: `dotnet test --filter RefreshTokenFormatTests`
Expected: **PASS**, 4 pruebas superadas.

- [ ] **Step 9: Crear el reloj fijo de las pruebas**

Crea `Backend/tests/Tfg.Api.IntegrationTests/FixedTimeProvider.cs`:

```csharp
namespace Tfg.Api.IntegrationTests;

/// <summary>
/// Reloj detenido en un instante concreto (EC-40.8). Permite emitir un token ya caducado
/// sin dormir la prueba quince minutos.
/// </summary>
/// <param name="now">Instante que devolverá siempre <see cref="GetUtcNow"/>.</param>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => now;
}
```

- [ ] **Step 10: Escribir las dos pruebas de cierre que faltan**

En `Backend/tests/Tfg.Api.IntegrationTests/WhoAmIEndpointTests.cs`, amplía los `using` y añade los
dos métodos y el ayudante al final de la clase:

```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Tfg.Application.Common.Interfaces;
using Tfg.Domain.Sessions;
using Tfg.Infrastructure.Identity;
```

```csharp
    /// <summary>
    /// El camino positivo: un token emitido por el propio sistema tiene que ser aceptado
    /// por el validador, y el sid tiene que llegar legible (RN-20.5, condición 5). Es la
    /// única prueba que distingue una cadena bien configurada de una rota, porque un 401
    /// sale igual en los dos casos.
    /// </summary>
    [Fact]
    public async Task WhoAmI_WithValidToken_ReturnsTheTokenSid_RN_20_5()
    {
        var tokenService = factory.Services.GetRequiredService<ITokenService>();
        var token = tokenService.CreateAccessToken(new Session { SessionId = 42, UserId = 7 });

        var body = await GetWhoAmIAsync(token, HttpStatusCode.OK);

        Assert.Equal("7", body.GetProperty("sub").GetString());
        Assert.Equal("42", body.GetProperty("sid").GetString());
    }

    /// <summary>
    /// Un token cuyo exp ya pasó debe rechazarse (RN-20.3, condición 1). Con el ClockSkew
    /// de cinco minutos que trae ASP.NET Core por omisión, esta prueba pasaría igual sin
    /// que la caducidad se respetase de verdad; con ClockSkew a cero, no.
    /// </summary>
    [Fact]
    public async Task WhoAmI_WithExpiredToken_Returns401_RN_20_3()
    {
        var options = factory.Services.GetRequiredService<IOptions<JwtOptions>>();
        var pastClock = new FixedTimeProvider(DateTimeOffset.UtcNow.AddHours(-1));
        var expiredService = new JwtTokenService(options, pastClock);

        var token = expiredService.CreateAccessToken(new Session { SessionId = 42, UserId = 7 });

        var body = await GetWhoAmIAsync(token, HttpStatusCode.Unauthorized);

        Assert.Equal("ERROR_UNAUTHENTICATED", body.GetProperty("code").GetString());
    }

    /// <summary>Llama al endpoint con el token dado y comprueba el código de estado.</summary>
    /// <param name="token">JWT que va en la cabecera <c>Authorization</c>.</param>
    /// <param name="expected">Código de estado que se espera.</param>
    /// <returns>El cuerpo de la respuesta, ya deserializado.</returns>
    private async Task<JsonElement> GetWhoAmIAsync(string token, HttpStatusCode expected)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(
            new Uri("/api/diagnostics/whoami", UriKind.Relative));

        Assert.Equal(expected, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
```

**No refactorices la primera prueba** para que use `GetWhoAmIAsync`: conserva su propia llamada
porque es la única que no envía cabecera de autorización, y meterla en el ayudante obligaría a que
el token fuese opcional.

- [ ] **Step 11: Ejecutar las dos pruebas nuevas y verificar que pasan**

Run: `dotnet test --filter WhoAmIEndpointTests`
Expected: **PASS**, 3 pruebas superadas.

> Si `WhoAmI_WithValidToken_ReturnsTheTokenSid_RN_20_5` devuelve 401, la causa está casi siempre en
> uno de estos tres sitios, por este orden: `ValidIssuer` / `ValidAudience` no coinciden con lo que
> escribe el emisor; el `Jwt:Secret` que usa la factoría no es el que valida el manejador; o
> `MapInboundClaims` sigue en `true` y el `sid` llegó con otro nombre. Los dos primeros dan 401; el
> tercero da 200 con `sid` a `null`.

- [ ] **Step 12: Ejecutar la batería completa**

Run: `dotnet test`
Expected: **7 pruebas superadas**, 0 fallidas, en los tres proyectos.

- [ ] **Step 13: Compilar la solución entera**

Run: `dotnet build tfgapp.sln`
Expected: `Build succeeded`, 0 avisos, 0 errores.

- [ ] **Step 14: Commit**

```bash
git add Backend/src/Tfg.Infrastructure Backend/src/Tfg.Application Backend/tests
git commit -m "INF-04: emisión de JWT y de tokens de refresco (RN-20.3, RN-SEG-02)

ITokenService es una fábrica de criptografía y no toca la base de datos: las filas
de sessions y refresh_tokens las creará el manejador de CU-02. CreateAccessToken
recibe la Session entera, no dos enteros, porque dos int seguidos del mismo tipo
son un intercambio silencioso esperando a ocurrir.

El secreto de refresco se hashea como cadena Base64Url, no como bytes crudos: es
lo que exige la condición 1 de RN-20.4, y lo protege una de las cuatro pruebas
obligatorias por EC-60.1 punto 3.

Añade Microsoft.IdentityModel.JsonWebTokens 8.19.2 a Tfg.Infrastructure, la única
dependencia nueva aprobada (EC-80.3); ya estaba en la solución de forma
transitiva vía JwtBearer.

Cierra F0: las dos pruebas restantes comprueban que emisión y validación casan y
que la caducidad se respeta con ClockSkew a cero."
```

---

## Task 8: Registro de verificación

Es el punto 4 de la definición de «Hecho» del backlog, el que el propio documento avisa de que
siempre se olvida.

**Files:**
- Modify: `docs/registro-de-verificacion.md`

**Interfaces:**
- Consumes: la salida real de los comandos de las tareas 1 a 7.
- Produces: nada de código.

- [ ] **Step 1: Añadir la sección del plan**

Al final de `docs/registro-de-verificacion.md`, siguiendo el formato de los tres registros ya
escritos —tabla resumen y luego una subsección con el detalle tarea por tarea—, añade:

```markdown
## Registro: plan «Andamiaje transversal (F0)»

Plan del 2026-08-26. Su texto vive en
`docs/superpowers/plans/2026-08-26-andamiaje-transversal-f0.md`, y su diseño en
`docs/superpowers/specs/2026-08-26-andamiaje-transversal-f0-design.md`.

Primer plan del repositorio con pruebas automáticas: siete, todas en
`Tfg.Api.IntegrationTests`. Cuatro son obligatorias por EC-60.1 punto 3 —el formato del token de
refresco— y tres las pide el criterio de terminación de F0, lo que satisface EC-60.3.

| Tarea | Cómo se verificó | Resultado |
|---|---|---|
| 1. Ocho enmiendas | `grep` de anclas y de `/Documentacion/` | (rellenar) |
| 2. TimeProvider | `dotnet build tfgapp.sln` | (rellenar) |
| 3. IAppDbContext | Compilación: `CS0535` si `AppDbContext` no la implementara | (rellenar) |
| 4. Contrato de error | Compilación, y `grep` de ASP.NET Core en `Domain` | (rellenar) |
| 5. Cadena JWT | Arranque con `Jwt:Secret` vacío | (rellenar) |
| 6. Arnés y endpoint | `dotnet test --filter WhoAmI_WithoutToken…` | (rellenar) |
| 7. Emisión de tokens | `dotnet test` completo | (rellenar) |
```

- [ ] **Step 2: Rellenar el detalle con la salida real**

Sustituye cada «(rellenar)» por el resultado que **realmente** obtuviste, y añade debajo de la tabla
una subsección con el comando exacto y su salida, como hacen los tres registros anteriores. Incluye
en particular:

- La decisión que tomaras sobre `CA1032` en la tarea 4, si llegó a saltar.
- Si hiciste falta ajustar el `BaseAddress` del cliente por `UseHttpsRedirection` (tarea 6).
- Si `traceId` aparece o no en el cuerpo del `ProblemDetails`, que es uno de los riesgos que el
  diseño dejó sin verificar (EC-80.6).
- Cualquier expectativa de este plan que resultara estar mal formulada. Los registros anteriores lo
  hacen y es la parte más útil de todo el documento.

**No inventes salidas.** Si un comando no se ejecutó, se escribe que no se ejecutó.

- [ ] **Step 3: Commit**

```bash
git add docs/registro-de-verificacion.md
git commit -m "Registro de verificación del plan de andamiaje transversal (F0)

Punto 4 de la definición de Hecho: qué se ejecutó de verdad para verificar cada
una de las ocho tareas, con su comando y su salida."
```

---

## Criterio de terminación de F0

Del spec, §Criterio de terminación. Compruébalos todos antes de dar la fase por cerrada:

1. `dotnet build tfgapp.sln` compila sin un solo aviso.
2. `dotnet test` da verde con las siete pruebas.
3. `WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1` recibe un `401` con cuerpo
   `ProblemDetails` y extensión `code`, no un `401` vacío.
4. La aplicación no arranca si falta `Jwt:Secret`, y el mensaje lo dice.
5. Lo ejecutado está anotado en `docs/registro-de-verificacion.md`.
6. La trazabilidad está al día.

## Riesgos conocidos

- **`CA1032` sobre `DomainException`** (tarea 4, paso 2). Con `AnalysisMode=Recommended` y
  `TreatWarningsAsErrors` puede exigir los constructores estándar de excepción. La salida está en
  el propio paso.
- **El enlace de `JwtOptions` con propiedades `init`** (tarea 5). El enlazador de configuración las
  escribe por reflexión y funciona, pero si algún valor llegara vacío, la salida es cambiar `init`
  por `set`. Lo detectaría el paso 7 de la tarea 5 o el `WhoAmI_WithValidToken…` de la tarea 7.
- **`app.UseHttpsRedirection()` en el servidor de pruebas** (tarea 6, paso 7). Sin puerto HTTPS
  configurado no redirige, pero si diera un `307` la salida es fijar el `BaseAddress` del cliente.
- **`traceId` en el `ProblemDetails`.** Se espera que `AddProblemDetails()` lo añada solo; no está
  verificado en este repositorio. Ninguna prueba de este plan depende de ello.
