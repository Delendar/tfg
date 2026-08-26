# 06 — Los ficheros de configuración del backend

> Ficheros explicados: `tfgapp.sln`, los siete `.csproj`, `Backend/Directory.Build.props`,
> los `.targets`, `.config/dotnet-tools.json`, `appsettings*.json`, `launchSettings.json`
> y los user-secrets.
> `.editorconfig` se explica en `08-configuracion-transversal.md`, porque gobierna los dos lados.

---

## 0. La pregunta que ordena todo esto

Casi toda la confusión con los ficheros de configuración viene de no saber **quién los lee y en qué
momento**. Un `.csproj` lo lee el compilador; un `launchSettings.json` no lo lee nadie en producción.
Antes de entrar en detalle, la tabla:

| Fichero | ¿Quién lo lee? | ¿Cuándo? | ¿Se versiona? |
|---|---|---|---|
| `tfgapp.sln` | Visual Studio, `dotnet build/test` | Al abrir o compilar la solución | ✅ |
| `*.csproj` | MSBuild | En cada compilación | ✅ |
| `Directory.Build.props` | MSBuild | Antes de cada `.csproj` | ✅ |
| `Directory.Build.targets` | MSBuild | Después de cada `.csproj` | ✅ (no existe hoy) |
| `obj/*.g.props` y `obj/*.g.targets` | MSBuild | Generados por `dotnet restore` | ❌ **generados** |
| `.config/dotnet-tools.json` | `dotnet tool` | En `dotnet tool restore` | ✅ |
| `appsettings.json` | El runtime de ASP.NET Core | Al arrancar el proceso | ✅ |
| `appsettings.Development.json` | El runtime, solo si el entorno es Development | Al arrancar | ✅ |
| **user-secrets** | El runtime, solo en Development | Al arrancar | ❌ **fuera del repo** |
| Variables de entorno | El runtime | Al arrancar | ❌ |
| `launchSettings.json` | `dotnet run`, VS, VS Code | Solo en desarrollo local | ✅ |

Fíjate en las dos últimas columnas: **lo que no se versiona es exactamente lo que contiene secretos o
depende de la máquina**. No es casualidad; es el criterio.

---

## 1. `tfgapp.sln` — la solución

### 1.1 Qué es, y sobre todo qué no es

Un `.sln` es **una lista de proyectos y una matriz de configuraciones**. Nada más. En particular:

> **El `.sln` no compila nada y no define ninguna dependencia real.**
> Quien compila es MSBuild leyendo los `.csproj`. Quien define que `Api` depende de `Application` es
> el `<ProjectReference>` del `.csproj`, no el `.sln`.

Si mañana borrases `tfgapp.sln`, `dotnet build Backend/src/Tfg.Api` seguiría funcionando igual. Lo
que perderías es la comodidad de compilar los siete proyectos con un comando y que el IDE los muestre
juntos.

### 1.2 Anatomía del fichero

```text
Microsoft Visual Studio Solution File, Format Version 12.00
```

Formato heredado de Visual Studio 2012, no es INI ni JSON ni XML: es un formato propio, con
tabuladores obligatorios. Es viejo y feo, y por eso Microsoft ha introducido **`.slnx`**, una versión
XML del mismo concepto. No hay ninguna razón para migrar a mitad de un TFG.

```text
Project("{2150E333-8FDC-42A3-9474-1A3956D46DE8}") = "Backend", "Backend", "{1AE8ACA6-...}"
```

Aquí hay **dos GUID distintos** y confundirlos es lo normal la primera vez:

- **El primero es el *tipo* de proyecto.** Es una constante universal, la misma en todos los `.sln`
  del mundo:
  - `{2150E333-8FDC-42A3-9474-1A3956D46DE8}` → **carpeta de solución** (una carpeta virtual, que no
    existe en disco);
  - `{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}` → **proyecto de C#**.
- **El segundo es la identidad** de ese proyecto concreto dentro de esta solución. Se genera al
  añadirlo y no debe cambiarse: es lo que referencian las secciones de abajo.

Las entradas `"Backend"` y `"src"` son **carpetas de solución**, es decir, organización del árbol que
ves en el IDE. Que coincidan con carpetas reales del disco es una decisión tuya, no una obligación:
por eso la sección final `NestedProjects` tiene que declarar explícitamente qué cuelga de qué.

```text
GlobalSection(SolutionConfigurationPlatforms) = preSolution
    Debug|Any CPU = Debug|Any CPU
    Debug|x64 = Debug|x64
    Debug|x86 = Debug|x86
    ...
```

La **matriz de configuraciones**: el producto cartesiano de configuraciones (`Debug`, `Release`) por
plataformas (`Any CPU`, `x64`, `x86`).

Y aquí hay algo curioso que merece la pena que veas, porque es ruido puro. Mira a qué se mapean:

```text
{FC28B858-...}.Debug|x64.ActiveCfg = Debug|Any CPU
{FC28B858-...}.Debug|x86.ActiveCfg = Debug|Any CPU
```

Las tres plataformas apuntan **a la misma**: `Any CPU`. Es lo correcto —una biblioteca .NET gestionada
no necesita compilarse por arquitectura— pero significa que `x64` y `x86` no aportan nada y solo
multiplican por tres las líneas del fichero. Es el resultado típico de haber creado la solución con
una plantilla del IDE. No lo toques: funciona, y limpiarlo es exactamente el refactor de código
ajeno al cambio que prohíbe EC-80.4.

**`Debug` y `Release`** sí importan y sí se usan:

| | `Debug` | `Release` |
|---|---|---|
| Optimizaciones del compilador | No | Sí |
| Símbolos de depuración | Completos | Reducidos |
| Constante `DEBUG` definida | Sí | No |
| Cuándo | Desarrollo y depuración | Medir rendimiento y desplegar |

`dotnet build` usa `Debug` por defecto; para lo otro, `dotnet build -c Release`.

### 1.3 Los siete proyectos y su grafo

```text
                    ┌──────────────┐
                    │  Tfg.Domain  │  ← sin ninguna referencia
                    └──────┬───────┘
                           ▲
                    ┌──────┴────────┐
                    │Tfg.Application│  ← + Microsoft.EntityFrameworkCore
                    └──────┬────────┘
                    ▲             ▲
      ┌─────────────┴──┐   ┌──────┴──────────────┐
      │    Tfg.Api     │──►│ Tfg.Infrastructure  │
      └────────────────┘   └─────────────────────┘
             ▲                  (Npgsql, Argon2,
             │                   NamingConventions)
      Tfg.Api.IntegrationTests

  Tfg.Domain.Tests ──► Tfg.Domain
  Tfg.Application.Tests ──► Tfg.Application
```

La flecha `Api → Infrastructure` es la única que rompe la simetría, y es deliberada: `Api` referencia
a `Infrastructure` **solo para llamar a `AddInfrastructure()` en el arranque**. Eso es el
*composition root* de `02-inyeccion-y-pipeline.md`.

---

## 2. Los `.csproj` — un proyecto cada uno

### 2.1 El formato SDK-style

```xml
<Project Sdk="Microsoft.NET.Sdk">
</Project>
```

Ese es `Tfg.Domain.csproj` **entero**. Compila igual que los demás y produce un `.dll` correcto.

Es posible porque el atributo `Sdk="Microsoft.NET.Sdk"` importa un conjunto enorme de valores por
defecto, y el más importante es el **globbing**: todos los `.cs` bajo el directorio del proyecto se
incluyen automáticamente. En el formato antiguo (anterior a 2017) había que listar cada fichero a
mano, y añadir una clase significaba editar el `.csproj`.

Los tres SDK que aparecen en el ecosistema:

| SDK | Para qué |
|---|---|
| `Microsoft.NET.Sdk` | Biblioteca o consola. Los seis proyectos salvo `Tfg.Api` |
| `Microsoft.NET.Sdk.Web` | Aplicación ASP.NET Core. **`Tfg.Api`**: añade el servidor, `wwwroot`, `launchSettings.json` y el paquete `FrameworkReference` de ASP.NET |
| `Microsoft.NET.Sdk.Razor` | Componentes Razor / Blazor. No se usa aquí |

> **`Tfg.Domain.csproj` está vacío, y eso es la mejor documentación de la arquitectura.**
> No tiene ni un `<ProjectReference>` ni un `<PackageReference>`. La regla «`Tfg.Domain` no
> referencia infraestructura» (**EC-40.1**) no depende de la buena voluntad de nadie: es
> mecánicamente imposible violarla sin editar este fichero, y editarlo es un cambio visible en el
> diff. Un fichero vacío que impone una regla es mejor que un párrafo de documentación que la pide.

### 2.2 Las dos clases de referencia

```xml
<ProjectReference Include="..\Tfg.Domain\Tfg.Domain.csproj" />   <!-- código de este repo -->
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="9.0.4" />  <!-- NuGet -->
```

Las referencias son **transitivas por defecto**: `Tfg.Api` referencia a `Tfg.Application`, que
referencia a `Tfg.Domain`, así que `Tfg.Api` ve los tipos de `Domain` sin declararlo. Por eso
`Program.cs` puede usar `AppDbContext` sin más.

Esa transitividad tiene una implicación de diseño incómoda que conviene tener presente: **la
transitividad no impone la dirección de la arquitectura, solo la permite**. Nada impide técnicamente
que un manejador de `Application` use un tipo de `Domain` que no debería. La regla de dependencias
entre *proyectos* sí está garantizada por los `.csproj`; la disciplina *dentro* de cada capa sigue
siendo humana y la vigilan EC-40.x.

### 2.3 `Tfg.Api.csproj`, el único con enjundia

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <UserSecretsId>5d853943-0acc-472d-887d-b283784bd64a</UserSecretsId>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.18" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="9.0.9" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.18">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\Tfg.Application\Tfg.Application.csproj" />
    <ProjectReference Include="..\Tfg.Infrastructure\Tfg.Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

**`<UserSecretsId>`** — un GUID que identifica **la carpeta fuera del repositorio** donde viven los
secretos de este proyecto. En Windows:

```text
%APPDATA%\Microsoft\UserSecrets\5d853943-0acc-472d-887d-b283784bd64a\secrets.json
```

Ahí es donde acaba tu `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..."`. El GUID
sí se versiona; el fichero al que apunta, no — está en tu perfil de usuario, no en el repositorio. Y
esto explica de una vez la nota de `CLAUDE.md` sobre por qué `dotnet ef` necesita `-s`:

> `-s Backend/src/Tfg.Api` le dice a `dotnet ef` **qué proyecto construye el host**. Solo ese
> proyecto tiene `UserSecretsId`, así que solo desde ahí se lee la cadena de conexión. Sin `-s`,
> `dotnet ef` intentaría arrancar el host desde `Tfg.Infrastructure`, que no tiene secretos, y falla
> con «Falta la cadena de conexión».

**`<PrivateAssets>all</PrivateAssets>`** en `EntityFrameworkCore.Design` — significa *«esta
dependencia no se propaga a quien me referencie»*. `Design` es la biblioteca que usa `dotnet ef` para
generar migraciones: la necesitas en tiempo de diseño y **no la quieres en producción**. Sin
`PrivateAssets`, `Tfg.Api.IntegrationTests` la heredaría por transitividad y acabaría en la salida
publicada. Es la contrapartida exacta de la transitividad de la sección 2.2: la forma de decir «hasta
aquí».

### 2.4 Los tres proyectos de test

Los tres son idénticos salvo por a quién referencian:

```xml
<PropertyGroup>
  <IsPackable>false</IsPackable>      <!-- no se empaqueta como NuGet: no es una librería -->
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />  <!-- el descubridor -->
  <PackageReference Include="xunit" Version="2.9.2" />                     <!-- el framework -->
  <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" /> <!-- el puente al IDE -->
  <PackageReference Include="coverlet.collector" Version="6.0.2" />        <!-- cobertura -->
</ItemGroup>

<ItemGroup>
  <Using Include="Xunit" />           <!-- using global: no hay que escribirlo en cada fichero -->
</ItemGroup>
```

`<Using Include="Xunit" />` es la forma declarativa de un **`global using`**: se combina con el
`<ImplicitUsings>enable</ImplicitUsings>` de `Directory.Build.props` para que ningún fichero de test
tenga que escribir `using Xunit;`.

`Tfg.Api.IntegrationTests` añade uno más, `Microsoft.AspNetCore.Mvc.Testing`, que es el que aporta
`WebApplicationFactory<T>`. Y ahí se cierra el círculo con `01-program-cs.md`: ese `T` es el
`public partial class Program;` del final de `Program.cs`.

> **Observación honesta sobre las versiones repetidas**
> `9.0.18` aparece en cuatro `.csproj`; los cuatro paquetes de test, en tres. Cuando eso empieza a
> divergir, la herramienta estándar es **Central Package Management**: un
> `Directory.Packages.props` con `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>`
> y las versiones en `<PackageVersion>`, de modo que los `.csproj` solo digan el nombre. No es una
> dependencia nueva, es una característica de MSBuild. Con siete proyectos aún no duele; anótalo
> para cuando duela.

---

## 3. `Directory.Build.props` — lo común, en un sitio

### 3.1 La magia: se importa solo

No hay ninguna línea en ningún `.csproj` que mencione `Directory.Build.props`. Funciona porque
MSBuild, antes de evaluar un proyecto, **sube por el árbol de directorios buscando un fichero con ese
nombre exacto, y se detiene en el primero que encuentra**.

```text
Backend/src/Tfg.Api/Tfg.Api.csproj
   ↑ ¿hay Directory.Build.props en Backend/src/Tfg.Api/?  no
   ↑ ¿en Backend/src/?                                     no
   ↑ ¿en Backend/?                                        ✅ SÍ → lo importa y PARA
```

Dos consecuencias que se aprenden a base de sorpresas:

1. **Se detiene en el primero.** Si algún día creases un `Backend/src/Directory.Build.props`, los
   proyectos de `src/` dejarían de ver el de `Backend/` — no se acumulan. Para encadenarlos hay que
   importar el de arriba explícitamente con
   `<Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />`.
2. **Está en `Backend/`, no en la raíz del repositorio**, y eso es intencionado. Cubre
   `Backend/src/*` y `Backend/tests/*`, que es exactamente lo que debe cubrir. En la raíz también
   alcanzaría a `utiles/password-hasher/`, que es una utilidad externa que no debe heredar
   `TreatWarningsAsErrors`.

### 3.2 Las seis propiedades

```xml
<TargetFramework>net9.0</TargetFramework>
<ImplicitUsings>enable</ImplicitUsings>
<Nullable>enable</Nullable>
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
<AnalysisMode>Recommended</AnalysisMode>
<GenerateDocumentationFile>true</GenerateDocumentationFile>
```

| Propiedad | Qué hace | Por qué está |
|---|---|---|
| `TargetFramework` | Versión de .NET. Una sola línea para los siete proyectos | Evita que uno se quede atrás al actualizar |
| `ImplicitUsings` | Añade los `using` habituales (`System`, `System.Linq`, `System.Collections.Generic`; en `Sdk.Web`, también los de ASP.NET Core) | Es por lo que `Program.cs` tiene solo dos `using` |
| `Nullable` | Análisis de nulabilidad: `string` no admite null, `string?` sí | **EC-20.10** modo estricto obligatorio |
| `TreatWarningsAsErrors` | Cualquier aviso **rompe la compilación** | El comentario del fichero lo dice: *«un aviso ignorado es una regla incumplida en silencio»* |
| `EnforceCodeStyleInBuild` | Evalúa las reglas `IDExxxx` de `.editorconfig` **durante la compilación**, no solo dentro del IDE | Sin esto, `.editorconfig` sería una sugerencia. Con esto, es una ley |
| `AnalysisMode` | Nivel de los analizadores de .NET (reglas `CAxxxx`) | `Recommended` es un punto medio razonable |
| `GenerateDocumentationFile` | Genera el `.xml` de documentación | **Y tiene un efecto secundario deliberado**, abajo |

### 3.3 El efecto secundario que hay que entender

El comentario del fichero es explícito y merece desmenuzarse:

```text
Necesario para que IDE0005 (using innecesario) se evalúe en compilación.
Como efecto secundario habilita CS1591 (miembro público sin comentario XML),
que .editorconfig activa solo en Tfg.Domain y Tfg.Application: es la
comprobación automática de EC-30.1.
```

La cadena completa:

```text
GenerateDocumentationFile = true
        │
        ├──► IDE0005 (using sin usar) pasa a evaluarse en compilación
        │      └──► + TreatWarningsAsErrors ⇒ un using de más NO COMPILA  (EC-20.2)
        │
        └──► CS1591 (miembro público sin ///) se activa EN TODAS PARTES
               └──► .editorconfig lo apaga globalmente:
                        dotnet_diagnostic.CS1591.severity = none
               └──► y lo reenciende SOLO donde EC-30.1 lo exige:
                        [Backend/src/Tfg.Domain/**/*.cs]      → error
                        [Backend/src/Tfg.Application/**/*.cs] → error
```

El resultado neto: **un miembro público sin `///` en `Domain` o `Application` no compila, y en
`Infrastructure` o `Api` sí**. Es EC-30.1 impuesta por la máquina en vez de por revisión humana, y
es un patrón que vale la pena reconocer: una propiedad global se enciende por su efecto principal, y
`.editorconfig` acota quirúrgicamente el efecto secundario.

---

## 4. `.props` frente a `.targets`

Aquí está la respuesta directa a tu pregunta. Y empieza por un dato:

> **No hay ni un solo `.targets` escrito a mano en este repositorio.**
> Los diez que encontrarás están todos bajo `obj/` y los genera la restauración de NuGet o la
> herramienta de EF Core. Son artefactos, no código.

### 4.1 La diferencia, en una línea

Los dos son ficheros de MSBuild con la misma sintaxis. **La diferencia es *cuándo* se importan:**

```text
       ┌────────────────────────────────────┐
       │  Directory.Build.props             │  ← ANTES del .csproj
       │  «los valores por defecto»         │
       └────────────────┬───────────────────┘
                        ▼
       ┌────────────────────────────────────┐
       │  Tfg.Api.csproj                    │  ← puede PISAR lo de arriba
       └────────────────┬───────────────────┘
                        ▼
       ┌────────────────────────────────────┐
       │  Directory.Build.targets           │  ← DESPUÉS del .csproj
       │  «la última palabra»               │
       └────────────────────────────────────┘
```

De ahí sale la regla práctica:

| | `.props` | `.targets` |
|---|---|---|
| Se importa | Al principio | Al final |
| El `.csproj` puede sobreescribirlo | **Sí** | No |
| Para qué sirve | Valores por defecto: `TargetFramework`, `Nullable`, versiones | Lógica: *targets* de compilación, pasos personalizados, propiedades que dependen de lo que el proyecto haya declarado |

**Por qué `TargetFramework` va en un `.props` y no en un `.targets`:** porque quieres que un proyecto
concreto pueda decir «yo compilo para `net8.0`» si algún día hace falta. En un `.targets` sería
inapelable.

### 4.2 Los `.targets` que sí tienes (y no escribiste)

```text
Backend/src/Tfg.Api/obj/Tfg.Api.csproj.nuget.g.props        ← generado por dotnet restore
Backend/src/Tfg.Api/obj/Tfg.Api.csproj.nuget.g.targets      ← generado por dotnet restore
Backend/src/Tfg.Api/obj/Tfg.Api.csproj.EntityFrameworkCore.targets  ← generado por dotnet ef
```

- **`*.nuget.g.props` / `*.nuget.g.targets`** — la `g` es de *generated*. Cuando `dotnet restore`
  descarga un paquete, escribe aquí las rutas a sus DLL y los *targets* que el paquete aporte. Es el
  pegamento entre NuGet y MSBuild, y se regenera en cada restauración. **Nunca se editan y nunca se
  versionan**: por eso `[Oo]bj/` está en `.gitignore`.
- **`*.EntityFrameworkCore.targets`** — lo deja `dotnet ef` para recordar contra qué proyecto se
  ejecutó.

> **Un hallazgo real de este repositorio**
> Existen dos ficheros en sitios donde no debería haber nada:
> ```text
> Backend/obj/Tfg.Api.EntityFrameworkCore.targets
> Backend/src/obj/Tfg.Insfraestructure.EntityFrameworkCore.targets
> ```
> No hay ningún proyecto en `Backend/` ni en `Backend/src/` — son directorios contenedores. Esos
> `obj/` son restos de haber lanzado `dotnet ef` desde el directorio equivocado. Y fíjate en el
> segundo nombre: **`Insfraestructure`**, con una errata que ni siquiera corresponde al proyecto
> actual (`Tfg.Infrastructure`).
>
> Son inofensivos —están bajo `obj/`, luego ignorados por git y regenerables— pero son basura. Se
> borran con `Remove-Item -Recurse Backend/obj, Backend/src/obj` y no vuelven si lanzas `dotnet ef`
> con `-p` y `-s` como manda `CLAUDE.md`. **No los he borrado**: es una acción destructiva sobre
> ficheros que no me pediste tocar.

### 4.3 Cuándo escribirías un `.targets` propio

Hay un candidato real y previsible en este proyecto: **copiar `tfgweb/dist/` al `wwwroot` de
`Tfg.Api` al publicar**. Hoy es un paso manual documentado en `file_structure.md` §6. Automatizado
sería algo así:

```xml
<!-- Backend/src/Tfg.Api/Tfg.Api.csproj, o un Directory.Build.targets -->
<Target Name="CompilarSpa" BeforeTargets="Publish">
  <Exec Command="npm ci"        WorkingDirectory="../../../tfgweb" />
  <Exec Command="npm run build" WorkingDirectory="../../../tfgweb" />
  <ItemGroup>
    <SpaDist Include="../../../tfgweb/dist/**" />
  </ItemGroup>
  <Copy SourceFiles="@(SpaDist)"
        DestinationFiles="@(SpaDist->'$(PublishDir)wwwroot/%(RecursiveDir)%(Filename)%(Extension)')" />
</Target>
```

Un **target** es una unidad de trabajo con nombre, enganchada al ciclo de compilación mediante
`BeforeTargets` / `AfterTargets`. Aquí `BeforeTargets="Publish"` significa «ejecútate justo antes de
publicar», así que `dotnet publish` construiría la SPA solo.

No lo implementes todavía: el despliegue no está en marcha y sería trabajo por adelantado. Pero
ahora sabes **qué** es un `.targets` y **cuál** sería el primero que este proyecto necesite.

---

## 5. `.config/dotnet-tools.json` — el manifiesto de herramientas locales

```json
{
  "version": 1,
  "isRoot": true,
  "tools": {
    "dotnet-ef": {
      "version": "9.0.18",
      "commands": ["dotnet-ef"],
      "rollForward": false
    }
  }
}
```

Una **herramienta local** es un ejecutable de .NET instalado *en el repositorio* en vez de en la
máquina. La diferencia práctica:

| | Global (`dotnet tool install -g`) | Local (este fichero) |
|---|---|---|
| Dónde vive | En tu perfil de usuario | En el repositorio (`.config/`) |
| Quién tiene la versión | Cada máquina la suya | **Todos la misma, versionada** |
| Cómo se obtiene | Cada uno la instala | `dotnet tool restore` |
| Cómo se invoca | `dotnet ef ...` | `dotnet ef ...` (idéntico) |

**Por qué importa aquí.** `dotnet-ef` genera las migraciones que están versionadas en el repositorio.
Si tú generas con 9.0.18 y otra máquina con 9.0.5, el código generado puede diferir y aparecen
diferencias espurias en el diff. Fijar la versión elimina esa clase entera de problema.

- **`isRoot: true`** — este manifiesto no hereda de otro más arriba. Corta la búsqueda ascendente,
  igual que `root = true` en `.editorconfig`.
- **`rollForward: false`** — si la máquina no tiene el SDK exacto, **falla en vez de improvisar**.
  Coherente con el resto del proyecto: fallo ruidoso mejor que comportamiento silenciosamente
  distinto.

Por eso `dotnet tool restore` es el primer comando de la sección de migraciones en `CLAUDE.md`: sin
él, `dotnet ef` no existe en un clon recién hecho.

---

## 6. La configuración en tiempo de ejecución: cuatro capas

Aquí es donde `01-program-cs.md` §3 se concreta. `WebApplication.CreateBuilder(args)` monta una
cadena de proveedores, y **cada capa pisa a la anterior**:

```text
   ┌─────────────────────────────────────────────────────────┐  ▲
   │ 5. Argumentos de línea de comandos                      │  │
   │    dotnet run -- --Jwt:AccessTokenMinutes=5             │  │ MÁS
   ├─────────────────────────────────────────────────────────┤  │ PRIORIDAD
   │ 4. Variables de entorno                                 │  │
   │    ConnectionStrings__DefaultConnection=...             │  │
   │    → EL DESPLIEGUE                                      │  │
   ├─────────────────────────────────────────────────────────┤  │
   │ 3. User-secrets  (SOLO si el entorno es Development)     │  │
   │    %APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\      │  │
   │    → TU MÁQUINA. Fuera del repositorio                  │  │
   ├─────────────────────────────────────────────────────────┤  │
   │ 2. appsettings.Development.json   (según el entorno)     │  │
   ├─────────────────────────────────────────────────────────┤  │
   │ 1. appsettings.json                                     │  │
   │    → LA BASE, versionada, sin secretos                  │  │
   └─────────────────────────────────────────────────────────┘  │
```

### 6.1 `appsettings.json`

```json
{
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
  "AllowedHosts": "*",
  "Jwt": { "Issuer": "tfg-api", "Audience": "tfg-web",
           "AccessTokenMinutes": 15, "RefreshTokenDays": 7 }
}
```

Lo importante es **lo que NO está**: no hay `ConnectionStrings`, y en `Jwt` **no hay `Secret`**.

Eso no es un olvido, es el diseño. Este fichero está versionado y cualquiera con acceso al
repositorio lo lee. Lo que contiene son valores que **no son secretos y sí son la política del
sistema**: los 15 minutos y los 7 días de RN-20.3, el emisor y la audiencia que valida
`AddJwtBearer` (ver `03-Program.futuro.cs` §3). El `Secret` llega por la capa 3 o la 4.

`"Microsoft.AspNetCore": "Warning"` merece una nota: sin esa línea, cada petición HTTP emitiría
varias líneas de log a nivel `Information` y la consola sería ilegible. Es un prefijo de espacio de
nombres: silencia todo lo que empiece por `Microsoft.AspNetCore` salvo avisos y errores.

### 6.2 `appsettings.Development.json`

```json
{
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } }
}
```

> **Un hallazgo: este fichero hoy no hace nada.**
> Su contenido es **idéntico** al bloque `Logging` de `appsettings.json`. Al ser la capa 2, lo
> sobreescribe... con los mismos valores. Borrarlo no cambiaría absolutamente ningún comportamiento.
>
> No es un error —lo genera así la plantilla `dotnet new webapi`— pero conviene saberlo, porque
> invita a un malentendido: al ver el fichero uno supone que Development tiene otro nivel de logs, y
> no es así. Su utilidad real llegará cuando quieras algo como
> `"Microsoft.EntityFrameworkCore.Database.Command": "Information"`, que imprime **el SQL que EF Core
> genera** — utilísimo cuando estés depurando los ejemplos de `05-estructura-y-clases.md`, y
> catastrófico en producción, porque el SQL lleva los valores de los parámetros.

### 6.3 User-secrets

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..." --project Backend/src/Tfg.Api
dotnet user-secrets set "Jwt:Secret" "..."                          --project Backend/src/Tfg.Api
dotnet user-secrets list --project Backend/src/Tfg.Api
```

Tres cosas que hay que tener claras:

1. **Solo se leen si el entorno es Development.** En producción esa capa ni se registra. No es un
   mecanismo de seguridad para despliegue.
2. **No están cifrados.** Es un `secrets.json` en claro en tu perfil de usuario. Lo único que aportan
   es estar **fuera del repositorio**, que es justamente el fallo que hay que evitar: un secreto en
   git queda en el historial para siempre, aunque lo borres después.
3. **`:` aquí, `__` en variables de entorno.** Son la misma clave. `.NET` traduce `__` a `:` porque
   los dos puntos no son legales en nombres de variable en todos los sistemas.

### 6.4 `launchSettings.json`

```json
{
  "profiles": {
    "http":  { "applicationUrl": "http://localhost:5058",
               "environmentVariables": { "ASPNETCORE_ENVIRONMENT": "Development" } },
    "https": { "applicationUrl": "https://localhost:7148;http://localhost:5058",
               "environmentVariables": { "ASPNETCORE_ENVIRONMENT": "Development" } }
  }
}
```

> **La regla de oro: `launchSettings.json` NO SE DESPLIEGA.**
> Lo leen `dotnet run`, Visual Studio y VS Code al arrancar en tu máquina. No se copia a la salida
> publicada, y en un servidor no existe. Escribir aquí algo de lo que dependa el comportamiento en
> producción es un error garantizado.

Es el fichero que responde a dos preguntas de `01-program-cs.md`:

- **De dónde salen los puertos 5058 y 7148** que documenta `CLAUDE.md`: de aquí, y de ningún otro
  sitio.
- **Quién pone `ASPNETCORE_ENVIRONMENT=Development`**, que es lo que hace verdadero el
  `if (app.Environment.IsDevelopment())`. En un servidor esa variable no está, el entorno es
  `Production` por defecto, y ni se expone OpenAPI ni se siembra el catálogo. **Fallo seguro por
  omisión.**

`"launchBrowser": false` evita que se abra una pestaña en cada arranque; con `"dotnetRunMessages": true`
se ven los mensajes de compilación de `dotnet run`. Para elegir perfil:
`dotnet run --project Backend/src/Tfg.Api --launch-profile https`.

---

## 7. Autocomprobación

**1. Borras `tfgapp.sln` por accidente. ¿Qué deja de funcionar?**

<details><summary>Respuesta</summary>

`dotnet build tfgapp.sln` y `dotnet test` sin argumentos, y el IDE deja de mostrar los siete
proyectos juntos. Nada más.

Cada proyecto sigue compilando con `dotnet build Backend/src/Tfg.Api`, porque **las dependencias
reales están en los `<ProjectReference>` de los `.csproj`**, no en el `.sln`. La solución es una lista
de proyectos y una matriz de configuraciones; no es un grafo de compilación.

Se regenera con `dotnet new sln` y `dotnet sln add`, aunque perderías las carpetas de solución
(`Backend`, `src`) porque son organización del IDE, no del disco.
</details>

**2. Quieres que `Tfg.Domain` compile con una versión de C# distinta de la de los demás. ¿Lo pones
en `Directory.Build.props` o en el `.csproj`?**

<details><summary>Respuesta</summary>

En el **`.csproj`** de `Tfg.Domain`. `Directory.Build.props` se importa **antes** del `.csproj`, así
que lo que declare el proyecto gana: es precisamente el mecanismo de excepción que el orden de
importación proporciona.

Ponerlo en el `.props` afectaría a los siete proyectos, que es lo contrario de lo que quieres. Y si
lo pusieras en un `Directory.Build.targets`, se importaría **después** del `.csproj` y el proyecto no
podría escaparse — que es justo el motivo por el que los valores por defecto van en `.props` y no en
`.targets`.
</details>

**3. Un compañero clona el repositorio y ejecuta `dotnet ef database update`. Falla con «Falta la
cadena de conexión». Ha copiado `appsettings.json` y no lo ha tocado. ¿Qué le falta?**

<details><summary>Respuesta</summary>

Dos cosas, y probablemente las dos:

1. **`dotnet tool restore`**, sin el cual `dotnet ef` ni siquiera existe: es una herramienta *local*
   declarada en `.config/dotnet-tools.json`, no está instalada en la máquina.
2. **Sus propios user-secrets.** `appsettings.json` **no contiene** `ConnectionStrings` a propósito:
   la cadena vive en `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`, que está fuera
   del repositorio. Tiene que ejecutar
   `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..." --project Backend/src/Tfg.Api`.

Y si le falla aun teniendo secretos, el tercer sospechoso es haber omitido `-s Backend/src/Tfg.Api`:
sin ese argumento, `dotnet ef` arranca el host desde `Tfg.Infrastructure`, que no tiene
`UserSecretsId` y por tanto no lee ningún secreto.

El mensaje de error, por cierto, es el de la guarda de `AddInfrastructure` (`02-inyeccion-y-pipeline.md`
§A.4): dice qué falta y cómo se arregla, en vez de un fallo críptico de Npgsql media hora después.
</details>

**4. Añades `<PackageReference Include="Serilog" Version="4.0.0" />` a `Tfg.Application`. ¿Rompe
alguna regla de la arquitectura?**

<details><summary>Respuesta</summary>

Dos, en realidad.

La primera es de proceso y es la que aplica de inmediato: **EC-80.3**, ninguna dependencia nueva sin
aprobación explícita. Antes de tocar el `.csproj`, se pregunta.

La segunda es de diseño. Serilog es infraestructura de registro de trazas, y por **EC-40.5** toda
dependencia externa entra en `Application` **como interfaz**, con la implementación en
`Infrastructure`. En este caso concreto ni siquiera hace falta interfaz propia: `Application` puede
inyectar `ILogger<T>` de `Microsoft.Extensions.Logging.Abstractions`, que es una abstracción sin
implementación, y `Program.cs` decide en el arranque que detrás está Serilog. La capa de aplicación
nunca llega a saber quién escribe los logs.

Nota de matiz: `Tfg.Application` **sí** referencia `Microsoft.EntityFrameworkCore`, que también es
infraestructura. Es una excepción deliberada y acotada: se usa solo para el tipo `DbSet<T>` de
`IAppDbContext`, y el proyecto la asume como parte de su pragmatismo declarado (sin `IRepository<T>`
genérico). Que exista una excepción documentada no abre la puerta a otras sin discutirlas.
</details>

**5. ¿Por qué los ficheros de `obj/` no se versionan, si `*.nuget.g.props` contiene información
necesaria para compilar?**

<details><summary>Respuesta</summary>

Porque son **derivados y reproducibles**: `dotnet restore` los regenera a partir de los
`<PackageReference>` de los `.csproj` y del `package` de NuGet. Versionar un derivado es garantizar
que un día se desincronice de su origen.

Además contienen **rutas absolutas de la máquina que restauró** (`C:\Users\alan\.nuget\packages\...`),
así que en otra máquina serían directamente incorrectos.

La fuente de verdad es el `.csproj`; `obj/` es caché. Por eso `[Oo]bj/` está en `.gitignore` con esa
grafía: cubre `obj/` y `Obj/`, porque Windows no distingue mayúsculas en los nombres de fichero pero
git sí.
</details>

---

**Siguiente:** `07-configuracion-frontend.md`.
