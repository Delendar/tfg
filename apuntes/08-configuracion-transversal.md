# 08 — Configuración transversal: editor, git y herramientas

> Ficheros explicados: `.editorconfig`, los dos `.gitignore`, `.vscode/` (los cuatro),
> `.claude/settings.json`, `.claude/settings.local.json`, `skills-lock.json` y `.vs/`.
> Estos ficheros no pertenecen ni al backend ni al frontend: gobiernan los dos, o gobiernan el
> entorno de trabajo.

---

## 0. Quién lee qué

| Fichero | ¿Quién lo lee? | ¿Se versiona? |
|---|---|---|
| `.editorconfig` | Tu editor **y el compilador de C#** | ✅ |
| `.gitignore` (raíz) | git | ✅ |
| `tfgweb/.gitignore` | git | ✅ |
| `.vscode/extensions.json` | VS Code | ✅ |
| `.vscode/tasks.json` | VS Code | ✅ |
| `.vscode/launch.json` | VS Code | ✅ |
| `.vscode/settings.json` | VS Code | ✅ |
| `.claude/settings.json` | Claude Code | ✅ |
| `.claude/settings.local.json` | Claude Code | ❌ es **local** |
| `skills-lock.json` | Claude Code | ✅ |
| `.vs/` | Visual Studio | ❌ ignorado |

---

## 1. `.editorconfig` — el único que compila

### 1.1 Qué es, en general y aquí

`.editorconfig` es un estándar multi-editor: VS Code, Visual Studio, JetBrains y Vim lo entienden.
Su propósito original es modesto —unificar indentación, codificación y fin de línea entre gente que
usa editores distintos— y en la mayoría de los proyectos no pasa de ahí.

**En este proyecto hace mucho más que eso**, y esa es la parte que hay que entender:

> Combinado con `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>` y
> `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` de `Directory.Build.props`, este fichero deja
> de ser una preferencia de editor y **pasa a formar parte del compilador**. Una regla incumplida no
> es un subrayado ondulado: es una compilación rota.

Su propia cabecera lo dice: *«Este fichero impone mecánicamente lo que una máquina puede comprobar de
`docs/CODING_STANDARDS.md`»*. Es la mitad automática de las reglas `EC-NN.N`; la otra mitad se
verifica leyendo.

### 1.2 `root = true` y la búsqueda ascendente

```ini
root = true
```

Igual que `Directory.Build.props` (`06` §3.1) y que `isRoot` en `dotnet-tools.json`, `.editorconfig`
se busca **subiendo por el árbol de directorios**. La diferencia es que aquí los ficheros **sí se
acumulan**: los de abajo pisan a los de arriba, sección por sección.

`root = true` corta la búsqueda. Sin esa línea, un `.editorconfig` en `E:\ALAN\dev\` o en tu carpeta
de usuario se aplicaría también a este proyecto, y el formato del código dependería de dónde tengas
clonado el repositorio. Con ella, el proyecto es autónomo.

### 1.3 Las secciones, de lo general a lo específico

Las secciones `[patrón]` se evalúan **en orden**, y las de abajo pisan a las de arriba. Por eso el
fichero va de lo general a lo particular.

```ini
[*]
charset = utf-8
end_of_line = lf
insert_final_newline = true
trim_trailing_whitespace = true
indent_style = space          # EC-20.1 sin tabulaciones
max_line_length = 100         # EC-20.7 la línea no pasa de 100 columnas
```

**`end_of_line = lf` en un proyecto de Windows** llama la atención, y es correcto: LF es lo que
esperan git, las herramientas de Unix y los servidores donde acaba desplegado el código. Fijarlo
evita el clásico *diff* en el que cambia el fichero entero porque alguien lo guardó con CRLF.

**`insert_final_newline` y `trim_trailing_whitespace`** son higiene de *diff*: sin la línea final, un
cambio al final del fichero aparece como dos líneas modificadas en vez de una; con espacios finales,
aparecen diferencias donde no hay ningún cambio real.

```ini
[*.{ts,tsx,js,jsx,mjs,cjs,json,jsonc,css,html,yml,yaml}]
indent_size = 2

[*.md]
indent_size = 2
trim_trailing_whitespace = false     # ← la excepción

[*.{csproj,props,targets,sln}]
indent_size = 2

[*.cs]
indent_size = 4
```

La asimetría 2 / 4 espacios no es capricho: es **EC-20.12**, que documenta la convención de cada
ecosistema. El mundo de .NET usa 4, el de JavaScript usa 2, y el proyecto sigue a cada uno en su
terreno en vez de imponer un criterio propio.

La excepción de Markdown tiene su motivo escrito en el propio fichero: *«en Markdown dos espacios
finales son un salto de línea deliberado»*. Recortarlos cambiaría el significado del texto. Es un
buen ejemplo de la disciplina de este repositorio: **cuando una regla se relaja, el motivo se deja
escrito junto a ella**.

Y fíjate en que la lista `[*.{csproj,props,targets,sln}]` **incluye `targets`** aunque no exista
ninguno (`06` §4). Está previsto para cuando lo haya.

### 1.4 La parte que rompe la compilación

```ini
[*.cs]
dotnet_diagnostic.CS0219.severity = error   # EC-20.2 variable asignada y nunca usada
dotnet_diagnostic.IDE0059.severity = error  # EC-20.2 asignación innecesaria
dotnet_diagnostic.IDE0005.severity = error  # EC-20.2 using sin usar
dotnet_diagnostic.IDE0011.severity = error  # EC-50.4 guardas siempre con llaves
dotnet_diagnostic.IDE0161.severity = error  # namespace file-scoped
dotnet_diagnostic.IDE1006.severity = error  # nomenclatura
```

Aquí `.editorconfig` deja de ser configuración de editor. Estos `dotnet_diagnostic.*.severity` son
instrucciones **para el compilador de C#**, y con `TreatWarningsAsErrors` cada una es una condición
de compilación.

Traducción práctica de dos de ellas:

- **`IDE0005` a `error`** significa que **un `using` de más no compila**. Vuelve a `01-program-cs.md`
  §3: por eso los dos únicos `using` de `Program.cs` apuntan a `Infrastructure`, y por eso un `using`
  de más ahí no sería cosmética sino la primera señal visible de una fuga de capas.
- **`IDE0161` a `error`** obliga al `namespace Tfg.Domain.Users;` con punto y coma, en vez del bloque
  con llaves. Es una decisión de estilo, pero al ser `error` es también la garantía de que todo el
  código se ve igual.

> **El comentario más útil del fichero**
> ```ini
> # Las reglas se evalúan de la última a la primera: las más específicas van
> # al final para que ganen a las generales.
> ```
> Las reglas de nomenclatura (`dotnet_naming_rule.*`) se evalúan **en orden inverso** al de
> escritura. Por eso «campos privados `_camelCase`» va después de «miembros públicos `PascalCase`»,
> y las constantes después de los campos privados: la más específica tiene que ganar. Si ordenas mal
> el bloque, las reglas se pisan y obtienes errores de nomenclatura desconcertantes en código que
> parece correcto.

### 1.5 Las tres secciones con ruta: el ajuste fino

Aquí está lo más elegante del fichero. Las secciones no tienen por qué ser extensiones: pueden ser
rutas, y eso permite aplicar una regla **solo donde una norma la exige**.

```ini
# EC-30.1: /// obligatorio en todo miembro público de Domain y Application
[Backend/src/Tfg.Domain/**/*.cs]
dotnet_diagnostic.CS1591.severity = error

[Backend/src/Tfg.Application/**/*.cs]
dotnet_diagnostic.CS1591.severity = error
```

Esto completa la cadena que empezaba en `Directory.Build.props` (`06` §3.3): `GenerateDocumentationFile`
enciende `CS1591` en todas partes, la sección `[*.cs]` lo apaga con `severity = none`, y estas dos
secciones lo vuelven a encender **solo en las dos capas donde EC-30.1 lo pide**. Resultado: un
miembro público sin `///` no compila en `Domain` ni en `Application`, y sí compila en `Infrastructure`
y `Api`.

```ini
# Código generado: no se revisa ni se le aplican los estándares.
[Backend/src/Tfg.Infrastructure/Persistence/Migrations/*.cs]
generated_code = true
dotnet_diagnostic.IDE0005.severity = none
dotnet_diagnostic.IDE0161.severity = none
```

Esta sección es la que explica una instrucción de `CLAUDE.md` que parece arbitraria:

> *«`-o Persistence/Migrations` es obligatorio en `migrations add`. Sin él, `dotnet ef` genera en
> `Migrations/` y el build falla»*

Ahora se ve por qué. `dotnet ef` genera código con `using` que no siempre usa y con `namespace` en
formato bloque. Con `TreatWarningsAsErrors`, ese código **no compilaría**. La exención está escrita
para una ruta literal, así que un fichero generado en `Migrations/` en vez de en
`Persistence/Migrations/` queda fuera de la exención y rompe la compilación. **La ruta no es una
preferencia de organización: es la condición para que el código generado compile.**

```ini
# EC-20.9 El vocabulario del dominio manda
[Backend/src/Tfg.Domain/Catalog/ProductAttribute.cs]
dotnet_code_quality.CA1711.allowed_suffixes = Attribute
```

Una excepción para **un único fichero**, y con el razonamiento escrito encima: `CA1711` avisa cuando
un tipo termina en `Attribute` sin derivar de `System.Attribute`, porque induce a confusión. Aquí el
sufijo viene del dominio (la tabla se llama `product_attributes`) y **EC-20.9** dice que el
vocabulario del dominio es obligatorio y no admite sinónimos.

Fíjate en el orden de prioridades que revela: **antes que callar al analizador se consideró renombrar
el tipo, y se descartó porque el nombre lo manda la especificación.** La excepción está acotada a un
fichero, no a un directorio ni al proyecto. Es la forma correcta de silenciar un analizador: lo
mínimo, y con el motivo escrito.

---

## 2. Los dos `.gitignore`

git aplica **todos** los `.gitignore` del árbol, y el más cercano al fichero gana. Aquí hay dos: el
de la raíz y el de `tfgweb/`, heredado de la plantilla de Vite.

### 2.1 Lo que está bien

```gitignore
# Artefactos de compilación de .NET
[Bb]in/
[Oo]bj/
*.user

# Node
node_modules/
dist/

# Variables de entorno locales (secretos)
.env.local
.env.*.local
```

`[Bb]in/` con corchetes cubre `bin/` y `Bin/`. **Windows no distingue mayúsculas en los nombres de
fichero, pero git sí**, así que la doble grafía evita que el mismo directorio se cuele por escribirse
distinto. Es una convención heredada de la plantilla oficial de .NET, y es correcta.

`.env.local` y `.env.*.local` son la contrapartida de lo explicado en `07` §6: la plantilla
`.env.example` se versiona, los valores reales no.

### 2.2 Un hallazgo: seis patrones de LaTeX que no ignoran nada

Mira las líneas 3 a 8 del `.gitignore` de la raíz:

```gitignore
.aux
.fdb_latexmk
.fls
.log
.out
.texput
```

**Ninguno de estos seis hace lo que parece.** Un patrón sin comodín coincide con un nombre **exacto**,
así que `.aux` solo ignora un fichero o directorio llamado literalmente `.aux`. Los artefactos que
produce LaTeX se llaman `memoria.aux`, `memoria.log`, `memoria.fls`... y **no** quedan cubiertos.

Comprobado, no supuesto:

```console
$ git check-ignore -v docs/memoria.aux
(sin salida: NO IGNORADO)

$ git check-ignore -v docs/.aux
.gitignore:3:.aux    docs/.aux
```

Lo correcto sería `*.aux`, `*.log`, `*.fls`, `*.fdb_latexmk`, `*.out`.

> **Cuidado con `*.log` en la raíz**, eso sí. Sería demasiado amplio: también taparía logs del backend
> que algún día quieras conservar. Lo prudente es acotarlo al directorio de la memoria:
> ```gitignore
> docs/*.aux
> docs/*.log
> docs/*.fls
> docs/*.fdb_latexmk
> docs/*.out
> docs/*.synctex.gz
> ```

### 2.3 Un segundo hallazgo, consecuencia del primero

Dos líneas del `.gitignore` apuntan a un directorio que ya no existe:

```gitignore
/Documentacion/memoria/mkaux/
Documentacion/memoria.synctex.gz
```

`CLAUDE.md` ya avisa de que los enlaces de la documentación siguen apuntando a `/Documentacion/...`
tras el renombrado a `docs/`. **El `.gitignore` tiene el mismo problema**, y aquí sí tuvo
consecuencias: el fichero está versionado.

```console
$ git ls-files docs/memoria.synctex.gz docs/memoria.pdf
docs/memoria.pdf
docs/memoria.synctex.gz
```

`memoria.synctex.gz` es un **artefacto de compilación** —el índice que usa SyncTeX para saltar entre
el PDF y el `.tex`— y está en el historial de git. Se regenera en cada compilación, así que ensucia
el *diff* cada vez que compilas la memoria.

Y aquí va la lección más importante sobre `.gitignore`, que casi todo el mundo aprende por las malas:

> **`.gitignore` solo afecta a los ficheros NO seguidos.**
> Arreglar el patrón no desversiona nada. Un fichero que ya está en el índice sigue estándolo para
> siempre, y git seguirá reportando sus cambios. Hace falta un paso explícito:
> ```bash
> git rm --cached docs/memoria.synctex.gz    # lo saca del índice, lo deja en disco
> ```
> `--cached` es la parte crítica: sin él, `git rm` borra también el fichero del disco.

(`docs/memoria.pdf` es distinto: un PDF compilado versionado es discutible, pero puede ser deliberado
para tener siempre a mano la última versión entregable de la memoria. Eso es decisión tuya, no un
error.)

**No he arreglado ninguna de las dos cosas**: cambiar patrones de `.gitignore` y desversionar ficheros
son acciones con efecto en el historial, y no me las pediste.

### 2.4 `tfgweb/.gitignore`

Es el de la plantilla de Vite, sin modificar:

```gitignore
node_modules
dist
dist-ssr
*.local
.vscode/*
!.vscode/extensions.json
*.sln
```

Dos curiosidades:

- **`!.vscode/extensions.json`** — el `!` es una **negación**: ignora todo `.vscode/` **salvo** ese
  fichero. Es una convención muy extendida y con buen criterio: las recomendaciones de extensiones
  son útiles para el equipo, las preferencias personales no. Aquí es inocuo porque el `.vscode/` real
  del proyecto está en la raíz, no dentro de `tfgweb/`.
- **`*.sln`** — irónico en un repositorio cuyo `.sln` es central. No causa daño porque `tfgapp.sln`
  está en la raíz y este `.gitignore` solo gobierna `tfgweb/` hacia abajo. Pero si algún día alguien
  crea un `.sln` dentro de `tfgweb/`, se lo tragará en silencio.

---

## 3. `.vscode/` — el entorno de trabajo compartido

Cuatro ficheros, y el criterio general es: **se versiona lo que es del proyecto, no lo que es tuyo**.

### 3.1 `extensions.json`

```json
{
  "recommendations": [
    "ms-dotnettools.csdevkit", "ms-dotnettools.csharp",
    "ms-ossdata.vscode-pgsql", "oxc.oxc-vscode",
    "bradlc.vscode-tailwindcss", "dbaeumer.vscode-eslint",
    "james-yu.latex-workshop"
  ]
}
```

VS Code las ofrece al abrir el proyecto por primera vez. No instala nada por su cuenta: es una
sugerencia.

Cada una corresponde a una decisión del stack: C# para el backend, `vscode-pgsql` para PostgreSQL,
`oxc-vscode` para oxlint, `vscode-tailwindcss` para el autocompletado de clases, `latex-workshop`
para la memoria.

> **`dbaeumer.vscode-eslint` sobra.** El proyecto usa **oxlint, no ESLint** (`CLAUDE.md` lo dice en
> mayúsculas), y no hay ningún fichero de configuración de ESLint en el repositorio. Es un resto de
> la plantilla; inofensivo, porque la extensión no encuentra configuración y no hace nada.

### 3.2 `tasks.json`

Seis tareas que envuelven los comandos de `CLAUDE.md` para poder lanzarlos desde la paleta:

| Tarea | Envuelve |
|---|---|
| `build` | `dotnet build tfgapp.sln` — tarea de compilación por defecto |
| `test` | `dotnet test tfgapp.sln` |
| `api: watch` | `dotnet watch run` con recarga en caliente |
| `web: dev` | `npm run dev` en `tfgweb` |
| `ef: migrations add` | `dotnet ef migrations add`, **con `-p`, `-s` y `-o` ya puestos** |
| `ef: database update` | `dotnet ef database update`, con `-p` y `-s` |

Las dos últimas son las valiosas, porque **eliminan por construcción el error que `CLAUDE.md` avisa
que se comete**: olvidar `-p`, `-s` o `-o`. La tarea los lleva escritos.

```json
"inputs": [{
  "id": "nombreMigracion",
  "type": "promptString",
  "description": "Nombre de la migración (PascalCase, p. ej. AnadirTablaLayouts)"
}]
```

`${input:nombreMigracion}` abre un cuadro de diálogo y sustituye lo que escribas.

> **Un hallazgo: el ejemplo del texto contradice la convención del proyecto.**
> El cuadro sugiere **`AnadirTablaLayouts`** — español. Pero `CLAUDE.md` es explícito:
>
> > *«Nombres de migración en inglés y `PascalCase`, con el verbo delante (`InitialCreate`,
> > `AddLayouts`): son identificadores y les aplica EC-10.3.»*
>
> Y las cuatro migraciones existentes lo cumplen: `InitialCreate`, `AddCatalogAndPricing`,
> `AddSessions`, `AddLayouts`. El ejemplo del cuadro de diálogo es el único sitio del repositorio que
> dice lo contrario — y es precisamente el sitio donde se lee justo antes de escribir el nombre.
>
> El arreglo es una línea: cambiar el texto a `«Nombre de la migración (inglés, PascalCase, verbo
> delante; p. ej. AddLayouts)»`. **No lo he hecho**: es un fichero que no me pediste tocar.

También merece un vistazo el `problemMatcher` de `web: dev`: es una expresión regular que convierte
la salida de Vite en entradas clicables del panel de problemas, y `beginsPattern` / `endsPattern`
(`"VITE v"` → `"ready in"`) le dicen a VS Code cuándo considerar que la tarea en segundo plano ha
terminado de arrancar. Es lo que permite que `launch.json` la use como `preLaunchTask` sin quedarse
colgado.

### 3.3 `launch.json`

```json
{ "name": "API (.NET)", "type": "coreclr", "preLaunchTask": "build",
  "program": ".../bin/Debug/net9.0/Tfg.Api.dll",
  "env": { "ASPNETCORE_ENVIRONMENT": "Development" },
  "serverReadyAction": { "action": "openExternally",
      "pattern": "\\bNow listening on:\\s+(https?://\\S+)",
      "uriFormat": "%s/openapi/v1.json" } }
```

Configuraciones de depuración. Tres detalles que enlazan con lo ya visto:

- **`"env": { "ASPNETCORE_ENVIRONMENT": "Development" }`** — segunda fuente de esa variable, junto a
  `launchSettings.json` (`06` §6.4). Al depurar desde VS Code manda esta.
- **`serverReadyAction`** — vigila la salida buscando *«Now listening on: …»* y abre el navegador en
  `/openapi/v1.json`. Solo tiene sentido porque `app.MapOpenApi()` está dentro del
  `if (IsDevelopment())`; en producción esa URL no existiría.
- **`compounds`** — «Aplicación completa (API + Web)» arranca las dos configuraciones a la vez, con
  `stopAll` para que parar una pare la otra. Es lo más cómodo del fichero y probablemente lo que más
  vas a usar.

### 3.4 `settings.json`

Es, con diferencia, el más largo de los cuatro, y **casi todo es configuración de LaTeX Workshop**:
recetas de compilación (`latexmk`, `lualatexmk`, `xelatexmk`, la cadena
`pdflatex → bibtex → pdflatex ×2`) y las herramientas que cada una invoca.

Es lo que hace que `docs/memoria.tex` se compile pulsando un botón, tal como documenta `CLAUDE.md`.
No hay mucho que explicar más allá de un aviso:

> `docs/memoria/modelo-tfg-fic-v1.6_2223xun/` es la plantilla oficial de la FIC, incorporada tal
> cual. **No se edita**: se usa como base. Las recetas de este fichero están pensadas para
> compilarla sin modificarla.

---

## 4. `.claude/` — dos ficheros con propósitos opuestos

```json
// .claude/settings.json — SE VERSIONA
{
  "enabledPlugins": {
    "frontend-design@claude-plugins-official": true,
    "clangd-lsp@claude-plugins-official": true,
    "ui-ux-pro-max@ui-ux-pro-max-skill": true,
    "superpowers@claude-plugins-official": true,
    "code-review@claude-code-plugins": true,
    "claude-md-management@claude-plugins-official": true
  }
}
```

```json
// .claude/settings.local.json — NO SE VERSIONA
{
  "permissions": {
    "allow": [
      "Bash(dotnet user-secrets *)",
      "Bash(rm -f tfgapp.sln)",
      "Bash(dotnet new *)",
      "Bash(dotnet sln *)",
      "Bash(dotnet build *)",
      "Bash(psql --version)"
    ]
  }
}
```

El patrón es **exactamente el mismo** que ya has visto tres veces en estos apuntes:

| Compartido, versionado | Local, ignorado |
|---|---|
| `appsettings.json` | user-secrets |
| `.env.example` | `.env.local` |
| `.claude/settings.json` | `.claude/settings.local.json` |

Lo compartido es **la configuración del proyecto**: qué plugins usa este repositorio, y por tanto qué
capacidades espera que estén disponibles. Lo local son **permisos que tú has concedido en tu
máquina**: qué comandos puede ejecutar el agente sin volver a preguntarte.

Y la razón de que los permisos sean locales se ve mirando la lista: `Bash(rm -f tfgapp.sln)` es una
autorización para borrar un fichero del proyecto. Versionarla sería concedérsela a cualquiera que
clone el repositorio, en una máquina que tú no controlas. **La confianza es de la persona y la
máquina, no del repositorio.**

Nota: `.claude/settings.local.json` no aparece en el `.gitignore` de la raíz porque **Claude Code lo
añade por sí mismo** al crearlo. Lo que sí hay en el `.gitignore` son entradas para los ficheros
descargados de la *skill* de shadcn (`.claude/skills/shadcn/*`), que son contenido de terceros
regenerable.

---

## 5. `skills-lock.json`

```json
{
  "version": 1,
  "skills": {
    "shadcn": {
      "source": "shadcn/ui",
      "sourceType": "github",
      "skillPath": "skills/shadcn/SKILL.md",
      "computedHash": "f99ef49d9909d380ca683ceb8dc8c25775c20ee38140112c394e037d8c11ee18"
    }
  }
}
```

Una *skill* es un conjunto de instrucciones que Claude Code carga cuando la tarea lo requiere; la de
shadcn viene del repositorio `shadcn/ui` de GitHub y explica cómo usar sus componentes — incluidas
las diferencias entre Base UI y Radix que `07` §5 señala como la principal fuente de ejemplos que no
compilan.

**El campo que importa es `computedHash`.** Es un SHA-256 del contenido descargado, y cumple aquí el
mismo papel que el hash de integridad de `package-lock.json`: fija **qué versión exacta** de esas
instrucciones usa este repositorio.

Compáralo con lo ya visto y el patrón queda claro:

| Fichero | Qué fija |
|---|---|
| `package-lock.json` | Versión y hash de cada paquete de npm |
| `.config/dotnet-tools.json` | Versión de `dotnet-ef`, con `rollForward: false` |
| `skills-lock.json` | Hash de las instrucciones de la *skill* de shadcn |

Los tres responden a la misma preocupación: **que el comportamiento no cambie bajo tus pies**. En
este caso concreto, que la *skill* actualizada aguas arriba no cambie silenciosamente las
convenciones con las que se genera el código de este proyecto. Se versiona por la misma razón que se
versiona un *lock file*.

---

## 6. `.vs/` — el que no deberías ver

`.vs/VSWorkspaceState.json` guarda estado de Visual Studio: qué nodos del explorador tenías
desplegados, qué ficheros abiertos. Es puramente personal, y está ignorado en la primera línea útil
del `.gitignore`:

```gitignore
.vs/
```

Aparece en el disco porque en algún momento se abrió la solución con Visual Studio. Es inofensivo, y
está correctamente fuera del repositorio. Su equivalente en el otro ecosistema es `node_modules/`:
existe en tu máquina, nunca en git.

---

## 7. Resumen: los cuatro patrones que se repiten

Si has leído los tres documentos de configuración (`06`, `07` y `08`), habrás visto que los mismos
cuatro patrones aparecen una y otra vez en ecosistemas distintos. Reconocerlos es más útil que
memorizar ficheros:

**1. Plantilla versionada + valores locales ignorados.**

```text
appsettings.json            ←→  user-secrets
.env.example                ←→  .env.local
.claude/settings.json       ←→  .claude/settings.local.json
```

**2. Configuración por capas, donde la más específica pisa a la general.**

```text
appsettings.json → appsettings.{Env}.json → user-secrets → variables de entorno
.env → .env.development → .env.local
[*] → [*.cs] → [Backend/src/Tfg.Domain/**/*.cs]   (.editorconfig)
```

**3. Fijar versiones para que nada cambie solo.**

```text
package-lock.json  ·  dotnet-tools.json (rollForward: false)  ·  skills-lock.json
```

**4. La regla escrita se impone con una máquina.**

```text
CODING_STANDARDS.md  ──┬──►  .editorconfig + TreatWarningsAsErrors   (C#)
                       └──►  .oxlintrc.json                          (TypeScript)
```

El cuarto es el que distingue a este repositorio de la mayoría. Una regla que solo vive en un
documento se incumple con el tiempo; una que rompe la compilación, no.

---

## 8. Autocomprobación

**1. Añades `*.aux` al `.gitignore` para arreglar lo de §2.2. ¿Basta con eso para que
`docs/memoria.synctex.gz` deje de ensuciar el `git status`?**

<details><summary>Respuesta</summary>

No, por dos motivos independientes.

Primero, `*.aux` no cubre `.synctex.gz`; harían falta también `*.synctex.gz` y los demás sufijos.

Y segundo, el importante: **`.gitignore` solo afecta a los ficheros que git no sigue todavía.**
`docs/memoria.synctex.gz` ya está en el índice (`git ls-files` lo confirma), y un fichero seguido
sigue siéndolo por muchos patrones que añadas. Hay que sacarlo explícitamente:

```bash
git rm --cached docs/memoria.synctex.gz
```

`--cached` deja el fichero en el disco y solo lo quita del índice. Sin esa opción, `git rm` lo borra
de verdad.

Es la trampa más común de `.gitignore` y conviene tenerla presente: el fichero describe qué **empezar**
a ignorar, no qué **dejar** de seguir.
</details>

**2. Generas una migración sin `-o Persistence/Migrations` y la compilación falla, aunque el código
generado sea válido. ¿Por qué?**

<details><summary>Respuesta</summary>

Por la sección de exención de `.editorconfig`, que está escrita para una **ruta literal**:

```ini
[Backend/src/Tfg.Infrastructure/Persistence/Migrations/*.cs]
generated_code = true
dotnet_diagnostic.IDE0005.severity = none
dotnet_diagnostic.IDE0161.severity = none
```

Sin `-o`, `dotnet ef` genera en `Migrations/` en vez de en `Persistence/Migrations/`, y ese fichero
queda **fuera** del patrón. Entonces le aplican las reglas generales de `[*.cs]`, que tienen `IDE0005`
e `IDE0161` a `error`; con `TreatWarningsAsErrors` de `Directory.Build.props`, la compilación se
rompe.

El código generado por EF Core trae `using` que no siempre usa y `namespace` en formato bloque —
exactamente los dos diagnósticos que la exención apaga.

La conclusión: **`-o Persistence/Migrations` no es una preferencia de organización, es la condición
para que el código generado compile.** Por eso la tarea `ef: migrations add` de `tasks.json` lo lleva
escrito.
</details>

**3. ¿Por qué `.claude/settings.json` se versiona y `.claude/settings.local.json` no, si los dos
configuran la misma herramienta?**

<details><summary>Respuesta</summary>

Porque configuran cosas de naturaleza distinta.

`settings.json` contiene **configuración del proyecto**: qué plugins usa este repositorio. Es una
propiedad del repositorio y debe ser igual para todo el que lo abra.

`settings.local.json` contiene **permisos concedidos por una persona en una máquina**. Mira la lista:
`Bash(rm -f tfgapp.sln)` autoriza a borrar un fichero del proyecto sin preguntar. Versionar eso sería
concederle ese permiso a cualquiera que clone el repositorio, en máquinas que tú no controlas y con
un contexto que no conoces.

Es el mismo criterio que separa `appsettings.json` de los user-secrets, y `.env.example` de
`.env.local`: **lo compartido describe el proyecto; lo local describe tu entorno y tu confianza.**
</details>

**4. ¿Qué diferencia hay entre `Directory.Build.props` y `.editorconfig` en cuanto a cómo se
encuentran?**

<details><summary>Respuesta</summary>

Los dos se buscan subiendo por el árbol de directorios, pero se comportan al revés:

- **`Directory.Build.props`**: MSBuild sube y **se detiene en el primero** que encuentra. No se
  acumulan. Para encadenar dos hay que importar el de arriba explícitamente con
  `GetPathOfFileAbove`.
- **`.editorconfig`**: se **acumulan**. El editor recoge todos los del camino hasta la raíz, y los de
  abajo pisan a los de arriba sección por sección. `root = true` es lo que corta la búsqueda.

Los dos comparten la idea de «configuración por proximidad», y los dos ofrecen una forma de cortar la
herencia (`root = true` en uno, la detención automática en el otro). Y `.config/dotnet-tools.json`
tiene su propia versión de lo mismo con `isRoot: true`. Tres herramientas distintas resolviendo el
mismo problema de tres maneras parecidas.
</details>

**5. Un compañero clona el repositorio, abre VS Code y ejecuta la tarea `ef: database update`. Falla.
Ha instalado todas las extensiones recomendadas. ¿Qué le falta?**

<details><summary>Respuesta</summary>

Las extensiones no tienen nada que ver: `tasks.json` solo lanza comandos de consola.

Le faltan las dos cosas de `06` §7, pregunta 3:

1. **`dotnet tool restore`** — `dotnet ef` es una herramienta **local** declarada en
   `.config/dotnet-tools.json`, no está instalada en la máquina. Sin restaurar, el comando no existe.
2. **Sus propios user-secrets** — `appsettings.json` no contiene `ConnectionStrings` a propósito. Sin
   `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..." --project Backend/src/Tfg.Api`,
   falla con el mensaje de la guarda de `AddInfrastructure`.

Y necesita, claro, un PostgreSQL levantado con el rol y la base de datos creados: eso está en
`docs/información_desarrollo.md`.

Lo que **no** le falta es acertar con `-p`, `-s` y `-o`: la tarea los lleva escritos, que es
precisamente para lo que existe.
</details>
