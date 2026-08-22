# Especificación: estándares de código del proyecto

Fecha: 2026-08-12
Estado: **implementado el 2026-08-22**. El resultado es
[docs/CODING_STANDARDS.md](/docs/CODING_STANDARDS.md); este documento se conserva como registro de
las decisiones y las alternativas descartadas.

Dos desviaciones respecto a lo planificado, ambas descubiertas al configurar las herramientas:

- **`;` y comillas no son automatizables.** oxlint no implementa `semi` ni `quotes` —deja el formato
  a un formateador—, así que EC-20.3 y la fila de comillas de EC-20.12 quedan con verificación
  manual en lugar de con la regla `oxc/no-missing-semicolon` que preveía la tabla de más abajo.
- **Tres reglas resultaron más automatizables de lo previsto.** `CS1591` limitado por ruta verifica
  EC-30.1 (`///` en `Domain` y `Application`), `no-restricted-imports` verifica EC-40.3
  (aislamiento entre módulos de `features/`) y `no-empty` verifica EC-50.2 en TypeScript. El plan
  las daba por manuales.

## Objetivo

Crear `docs/CODING_STANDARDS.md` como **fuente única de las reglas de código** del
proyecto, y respaldarlo con la configuración de herramientas que impone mecánicamente todo lo
que una máquina puede comprobar.

El documento sirve a dos lectores a la vez: el desarrollador y los agentes de IA que escriben
código en el repositorio. Ambos necesitan lo mismo —una regla inequívoca— pero el segundo
necesita además que la regla sea imperativa y esté enunciada en una sola frase.

### Problemas que resuelve

Los cuatro modos de fallo identificados, en orden de aparición en el documento:

1. **Deriva arquitectónica**: código que rompe las capas de Clean Architecture, mete EF Core en
   `Domain`, pone lógica en los controladores o importa del interior de otro `feature`.
2. **Estilo y forma inconsistentes**: nomenclatura, comentarios, formato y manejo de errores
   distintos en cada fichero.
3. **Trazabilidad perdida**: código que no enlaza con su `CU-NN` / `RN-NN`, rompiendo la
   convención de trazabilidad del TFG.
4. **Volumen y sobreingeniería**: abstracciones prematuras, capas innecesarias y tests de relleno.

### Restricción de plazo

El proyecto tiene plazo de entrega. Se traduce en una decisión concreta que atraviesa la
especificación: **la automatización de tests se limita al mínimo indispensable**. Los tests más
amplios se escriben solo cuando se piden de forma explícita.

## Decisiones tomadas

| Decisión | Elección | Motivo |
|---|---|---|
| Solape con `CLAUDE.md` y `file_structure.md` | `CODING_STANDARDS.md` es la fuente; los demás enlazan | Una regla, un sitio. Evita la divergencia silenciosa |
| Registro | Regla imperativa + justificación breve + ejemplo | Un solo documento sirve al agente y al tribunal |
| Organización | Por eje transversal, con IDs `EC-NN.N` por decenas | Réplica de la convención ya usada en `logica-de-negocio.md` |
| Imposición | Documento + configuración de linters | Un estándar solo en prosa se incumple en silencio |
| Convenciones de forma | Por lenguaje: reglas del usuario íntegras en TS; convención .NET en C# | Evita reformatear lo existente y pelearse con los analizadores |
| Tests | Mínimo indispensable, resto bajo petición explícita | Restricción de plazo |

### Alternativas descartadas

- **Documento autónomo que repite arquitectura y estructura**: más cómodo para un agente con
  contexto limitado, pero acepta duplicación con `file_structure.md` y su divergencia posterior.
- **Organización por tecnología** (C# / TypeScript / SQL): cómodo de consultar, pero las reglas
  importantes —trazabilidad, límites de capas, comentarios— son transversales y se escribirían
  dos veces.
- **Checklist por momento** (antes de escribir / al escribir / antes de commit): operativo, pero
  no defendible en la memoria y pierde la citabilidad por ID. Se recupera como apéndice.
- **TDD estricto** y **cobertura por objetivo numérico**: descartados por plazo y porque el
  segundo incentiva tests de relleno.
- **Uniformidad total de forma entre C# y TS** (2 espacios, `SCREAMING_SNAKE_CASE` y prohibición
  de `var` también en C#): coherencia visual a cambio de reformatear los ficheros existentes,
  desactivar `CA1707` y separarse de lo que espera cualquier lector de .NET.

## Ficheros afectados

| Fichero | Acción |
|---|---|
| `docs/CODING_STANDARDS.md` | **Nuevo.** Fuente única de las reglas de código |
| `CLAUDE.md` | Puntero obligatorio al documento; el contenido con forma de regla se traslada |
| `docs/file_structure.md` §7 | Se traslada íntegra y se sustituye por un enlace |
| `.editorconfig` (raíz) | **Nuevo.** Formato y severidad de los analizadores de .NET |
| `Backend/Directory.Build.props` | **Nuevo.** Propiedades comunes a los cuatro proyectos |
| `tfgweb/.oxlintrc.json` | Ampliado desde las dos reglas actuales |
| `tfgweb/tsconfig.app.json` | Añadir `"strict": true` (hoy ausente) |

`CLAUDE.md` conserva las **decisiones** de arquitectura; solo se traslada lo que tiene forma de
**regla de código**: nomenclatura por capa, formato `ProblemDetails` y la relación entre la
validación de cliente y la de servidor.

La sección §7 «Convenciones transversales» de `file_structure.md` es hoy el único punto del
repositorio con forma de regla de código, y por tanto lo que se duplicaría de no trasladarse.

## Esquema de identificadores

`EC-NN.N` (Estándar de Código), agrupado por decenas igual que las `RN-NN.N`:

```
EC-10  Principios generales          EC-50  Errores y validación
EC-20  Nomenclatura y formato        EC-60  Tests
EC-30  Comentarios y documentación   EC-70  Trazabilidad
EC-40  Arquitectura y límites        EC-80  Trabajo asistido por LLM
```

El identificador permite citar la regla desde una revisión de código o un mensaje de commit
(«incumple EC-40.1»), igual que hoy se cita `RN-10.1`.

La forma es siempre `EC-NN.N`, con la decena como agrupador y el sufijo como número de regla
dentro de ella. Los sufijos concretos se asignan al redactar el documento; esta especificación
enumera el contenido de cada decena pero no fija su numeración interna.

## Anatomía de una regla

Cada regla consta de enunciado imperativo, justificación breve y un campo **Verificación** que
indica si la comprueba la máquina o una persona:

```markdown
### EC-40.1 Tfg.Domain no referencia infraestructura

Ningún fichero de `Tfg.Domain` contiene `using Microsoft.EntityFrameworkCore`
ni referencia paquete alguno de persistencia, red o serialización.

**Por qué:** es la frontera que hace verificables las reglas de negocio sin
base de datos. Si se cruza, la Clean Architecture deja de aportar nada.

**Verificación:** manual — revisar el `.csproj` de `Tfg.Domain` en cada cambio.
```

Cuando la verificación es automática, el campo nombra el mecanismo (`CA1051`,
`oxlint react/rules-of-hooks`, `TreatWarningsAsErrors`).

**Regla de redacción:** las reglas con verificación automática se enuncian y justifican **sin
ejemplos** —el ejemplo lo da el error del compilador—. Los ejemplos ✓/✗ se reservan para lo que
solo comprueba una persona: límites de capas, comentarios que explican el porqué, trazabilidad
`CU`/`RN` y la decena EC-80.

## Contenido del documento

### EC-10 Principios generales

- La especificación manda sobre el código: si el código necesita algo que el diseño no contempla,
  se corrige antes el diseño.
- YAGNI: ninguna abstracción sin dos usos reales.
- Identificadores en inglés; comentarios y documentación en español. Es la convención de facto
  de `User.cs` y `Argon2PasswordHasher.cs`.
- Leer el documento de diseño de la funcionalidad antes de escribir código.

### EC-20 Nomenclatura y formato

Reglas comunes a ambos lenguajes:

- Sin tabulaciones.
- Ninguna variable, parámetro ni importación sin usar.
- `;` como fin de instrucción.
- Campos privados con prefijo de barra baja: `_privateField`.
- Variables y propiedades booleanas con prefijo `is`, `has`, `should` o `can`, el que mejor
  describa el caso. Ejemplo existente: `User.IsVerified`.
- Un tipo público por fichero; el nombre del fichero coincide con el del tipo.
- Línea de 100 columnas.
- Umbral de tamaño orientativo (≈300 líneas en C#, ≈200 en `.tsx`) tratado como **síntoma**, no
  como error: si se supera, el fichero hace demasiadas cosas.
- Vocabulario del dominio obligatorio y sin sinónimos: plano → `Layout`, punto de venta →
  `PointOfSale`. Nunca `Store`, `Map` ni `Plan`. Sin abreviaturas fuera del glosario de
  `diseño-tfg.md`.

Reglas específicas por lenguaje:

| Aspecto | TypeScript | C# |
|---|---|---|
| Indentación | 2 espacios | 4 espacios |
| Constantes | `SCREAMING_SNAKE_CASE` | `PascalCase` |
| Declaración | `const` preferente, `let` si hay reasignación, **nunca `var`** | `var` permitido cuando el tipo es evidente en la línea |
| Cadenas | Comilla simple; doble solo si la cadena contiene una comilla simple | Comilla doble (impuesto por el lenguaje) |
| Identificadores | `camelCase` | `PascalCase` |

En PostgreSQL, `snake_case`, generado automáticamente por `EFCore.NamingConventions`.

La divergencia es deliberada: en TypeScript `var` es un defecto heredado con ámbito de función y
prohibirlo es correcto; en C# `var` es inferencia de tipos idiomática y el código existente la
usa sistemáticamente. Son dos reglas distintas que comparten palabra.

- Modo estricto obligatorio: `"strict": true` en TypeScript, `<Nullable>enable</Nullable>` en C#.
- Prohibido `any` salvo que sea indispensable; la excepción exige un comentario en la misma línea
  que justifique el motivo.

### EC-30 Comentarios y documentación

- `///` en español en todo miembro público de `Domain` y `Application`.
- El comentario explica **por qué**, nunca parafrasea la línea.
- `<remarks>` para decisiones no evidentes. Referencia existente: la justificación del formato
  PHC en `Argon2PasswordHasher`.
- Cuando el código implementa una regla de negocio, el comentario cita su `RN-NN`.
- Prohibido el código comentado y los `TODO` sin fecha.

### EC-40 Arquitectura y límites

Esta decena **enuncia y enlaza** a `file_structure.md`; no copia su contenido.

- `Tfg.Domain` no contiene `using` de infraestructura.
- Los controladores no contienen lógica: validan la entrada, invocan el manejador y traducen el
  resultado a HTTP.
- Un módulo de `features/` no importa del interior de otro.
- El estado de servidor vive en TanStack Query, nunca en Zustand.
- Toda dependencia externa entra como interfaz en `Application/Common/Interfaces/`.
- Un caso de uso, un directorio nombrado por su `CU-NN`.

### EC-50 Errores y validación

- Los errores de la API se devuelven como `ProblemDetails` (RFC 7807), con el código de la regla
  de negocio en el cuerpo.
- Ninguna excepción se captura y descarta en silencio.
- La validación autoritativa es la del servidor; los esquemas Zod la replican en cliente.
- Guardas al principio del método y siempre con llaves.
- Para fallos esperados se emplea un resultado o un patrón `TryParse`, no excepciones. Referencia
  existente: `Argon2PasswordHasher.TryParse`.

### EC-60 Tests

Redactada bajo la restricción de plazo.

**Obligatorio en tres sitios, y solo en tres:**

1. Reglas `RN-NN` implementadas en `Domain`.
2. Invariantes del plano (`diseño-tfg.md#planos-validacion`).
3. Parseo y serialización de formatos externos: cadena PHC, JSON del plano.

Son los puntos donde un fallo es silencioso y caro de detectar.

**Prohibido:** tests de DTOs, de la configuración fluida de EF, de componentes de
`components/ui/`, tests de humo y todo test que se limite a repetir la implementación.

**Todo lo demás se escribe solo cuando se pide de forma explícita.** Un agente no añade tests por
iniciativa propia.

Cada test nombra en su título la regla que protege.

### EC-70 Trazabilidad

- El directorio del manejador y su comentario `///` nombran el `CU-NN` correspondiente.
- Todo código que implementa una regla de negocio cita su `RN-NN`.
- Si el código necesita una regla que no existe, se añade primero a `logica-de-negocio.md` con su
  trazabilidad, y después se implementa.
- Mensajes de commit en español, citando `CU`/`RN` cuando aplique.

### EC-80 Trabajo asistido por LLM

Decena sin equivalente en ningún documento actual del repositorio.

- Leer el documento de diseño de la funcionalidad y este documento antes de escribir.
- **No inventar reglas de negocio.** Si falta una, preguntar en lugar de decidirla.
- Ninguna dependencia nueva sin aprobación explícita.
- No reformatear ni refactorizar código ajeno al cambio en curso.
- Entregar el mínimo que cumple el requisito; sin abstracción especulativa.
- **Declarar explícitamente lo no verificado**: si el código no se ha compilado ni ejecutado, se
  dice, en lugar de afirmar que funciona.
- No crear ficheros de documentación ni de resumen que no se hayan pedido.

### Apéndice: lista de comprobación previa al commit

Sin reglas nuevas: enlaces a las `EC-NN` que conviene repasar antes de confirmar un cambio.

## Configuración de herramientas

| Regla | Mecanismo | Fichero |
|---|---|---|
| Sin tabs; 2 esp. TS / 4 esp. C# | `indent_style`, `indent_size` por extensión | `.editorconfig` |
| Sin variables sin usar | `IDE0059` / `CS0219` como error · `no-unused-vars` | `.editorconfig`, `.oxlintrc.json` |
| `;` obligatorio | `oxc/no-missing-semicolon` | `.oxlintrc.json` |
| `SCREAMING_SNAKE_CASE` en constantes TS | No automatizable en oxlint — convención documentada en EC-20 + revisión | `CODING_STANDARDS.md` |
| `_campoPrivado` | `dotnet_naming_rule` para campos privados | `.editorconfig` |
| Booleanos `is`/`has`/`should`/`can` | No automatizable — regla de EC-20 con ejemplos | `CODING_STANDARDS.md` |
| Modo estricto | `"strict": true` · `<Nullable>enable</Nullable>` centralizado | `tsconfig.app.json`, `Directory.Build.props` |
| Sin `any` salvo justificado | `typescript/no-explicit-any` como error; la excepción exige comentario con motivo | `.oxlintrc.json` |
| `const` sobre `let`, nunca `var` (TS) | `prefer-const`, `no-var` como error | `.oxlintrc.json` |
| Comilla simple con excepción | `quotes: ["error", "single", { "avoidEscape": true }]` | `.oxlintrc.json` |
| Avisos como errores | `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` | `Directory.Build.props` |

### Estado de partida

- `tfgweb/tsconfig.app.json` **no tiene `"strict": true`**. Tiene `noUnusedLocals` y
  `noUnusedParameters`, pero no el modo estricto. Hay que añadirlo.
- `<Nullable>enable</Nullable>` ya está presente, pero repetido en cada `.csproj`. Se centraliza
  en `Directory.Build.props`.
- `tfgweb/.oxlintrc.json` contiene hoy dos reglas de React (`rules-of-hooks`,
  `only-export-components`). Se conservan.
- No existe `.editorconfig` ni `Directory.Build.props`.

## Criterios de aceptación

1. `docs/CODING_STANDARDS.md` existe, cubre las ocho decenas y toda regla lleva su
   campo **Verificación**.
2. Ninguna regla de código aparece enunciada en dos documentos. `CLAUDE.md` y `file_structure.md`
   enlazan a `CODING_STANDARDS.md` donde antes describían.
3. `dotnet build tfgapp.sln` compila con `TreatWarningsAsErrors` activo. Activar los analizadores
   puede sacar a la luz avisos en el código ya escrito; cada uno se corrige, o se rebaja su
   severidad en `.editorconfig` dejando escrito el motivo. Lo que no se acepta es dejar el
   proyecto sin compilar.
4. `npm run lint` en `tfgweb` pasa con la configuración ampliada, bajo el mismo criterio.
5. `npm run build` en `tfgweb` compila con `"strict": true`. El código actual es andamiaje de
   Vite, así que se espera poco o ningún ajuste; si `strict` rompe algo, se corrige el código,
   no se desactiva la opción.
6. Cada regla del usuario recogida en la conversación aparece en el documento, con su ámbito de
   lenguaje explícito cuando difiere entre C# y TypeScript.

## Fuera de alcance

- Verificación en integración continua o en hooks de git. Se consideró y se descartó para esta
  iteración; el diseño no lo impide.
- Configuración de un ejecutor de tests. `file_structure.md` prevé `vitest` y tres proyectos de
  test, pero no hay nada instalado. EC-60 fija la política; la infraestructura es trabajo aparte.
- Reformateo o reescritura del código C# y TypeScript ya existente.
