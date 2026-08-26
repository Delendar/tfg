# Apuntes — arranque, inyección de dependencias y acceso a datos

Material de aprendizaje sobre el backend del TFG. **Esta carpeta se versiona**, para poder
consultarla desde cualquier máquina. Que esté en el repositorio no la convierte en documentación del
proyecto: la documentación oficial vive en `docs/` y manda sobre cualquier cosa escrita aquí.

## Orden de lectura

| # | Documento | Responde a |
|---|---|---|
| 1 | [`01-program-cs.md`](./01-program-cs.md) | ¿Qué hace exactamente cada línea de `Program.cs`? ¿Por qué hay dos fases? ¿Qué es ese `public partial class Program;`? |
| 2 | [`02-inyeccion-y-pipeline.md`](./02-inyeccion-y-pipeline.md) | ¿Qué ocurre de verdad en `builder.Services.Add...`? ¿Singleton, Scoped o Transient? ¿Por qué el orden de los `app.Use...` no es cuestión de gusto? |
| 3 | [`03-Program.futuro.cs`](./03-Program.futuro.cs) | ¿Cómo será `Program.cs` cuando estén todas las funcionalidades? Mockup comentado, **no compila** |
| 4 | [`04-sessions-vs-jwt.md`](./04-sessions-vs-jwt.md) | Si el JWT es *stateless* y ya existe `refresh_tokens`, ¿para qué la tabla `sessions`? ¿Qué es el `session_id`? |
| 5 | [`05-estructura-y-clases.md`](./05-estructura-y-clases.md) | ¿Qué clases hay que escribir y dónde va cada una? ¿Hace falta middleware para el JWT? ¿Cómo se usa `IAppDbContext` desde un manejador? ¿Por qué un manejador lanza en vez de devolver un `Result`? |
| 6 | [`06-configuracion-backend.md`](./06-configuracion-backend.md) | `.sln`, `.csproj`, `Directory.Build.props`, los `.targets`, `dotnet-tools.json`, `appsettings*.json`, `launchSettings.json` y los user-secrets |
| 7 | [`07-configuracion-frontend.md`](./07-configuracion-frontend.md) | `package.json` y el *lock*, los tres `tsconfig`, `vite.config.ts`, `.oxlintrc.json`, `components.json` y los `.env` |
| 8 | [`08-configuracion-transversal.md`](./08-configuracion-transversal.md) | `.editorconfig`, los dos `.gitignore`, `.vscode/`, `.claude/` y `skills-lock.json` |
| 9 | [`09-roadmap.md`](./09-roadmap.md) | ¿En qué orden se implementa todo esto, y **por qué ese orden**? ¿Qué se recorta si falta tiempo? |
| 10 | [`10-backlog.md`](./10-backlog.md) | El tablero kanban: una tarjeta por caso de uso, con dependencias y criterios de aceptación |

Los documentos 1 y 2 son la base; 3, 4 y 5 se apoyan en ellos pero se pueden leer sueltos. El bloque
6–8 es independiente del 1–5: va sobre ficheros de configuración, no sobre código. El 8 cierra con
un resumen de los cuatro patrones que se repiten en los tres.

El 9 y el 10 son de planificación, no de aprendizaje: el 9 explica los criterios de orden y el 10
los convierte en tarjetas. Léelos en ese orden — el backlog sin el roadmap es una lista de tareas
sin motivo.

## Cómo están escritos

- Cada sección abre con **el problema que resuelve** antes de enseñar la solución.
- Los fallos frecuentes van marcados como **el error típico** — casi todos son silenciosos: compilan,
  arrancan y no hacen lo que crees.
- Cada documento cierra con **preguntas de autocomprobación** con la respuesta plegada. Intenta
  responderlas antes de abrirlas.
- Todo está contrastado con el código real del repositorio y con `docs/`. Donde algo **no** está
  decidido, se dice explícitamente en vez de inventarlo (EC-80.2).

## Lo que estos apuntes dicen que falta decidir

Cuatro cosas que aparecerán al implementar, y que por **EC-70.3** deben escribirse en el diseño antes
que en el código:

1. **Cómo identifica el servidor «la sesión actual»** en CU-03 y CU-04. RN-20.5 exige revocar «esta
   familia» y «todas menos esta», pero nada especifica cómo llega esa información desde el cliente.
   Las dos vías posibles y sus contrapartidas están en `04-sessions-vs-jwt.md` §5.
2. **El idioma de los segmentos de URL.** EC-10.3 fija tipos, métodos, variables, tablas y ficheros
   en inglés, pero no menciona las rutas HTTP. Los ejemplos de `05-estructura-y-clases.md` usan
   inglés por coherencia con los nombres de tabla; conviene fijarlo antes del primer controlador.
3. **No hay ninguna regla de contraseña.** Ni longitud mínima ni complejidad: RN-SEG-01 dice cómo
   hashearla, no cómo debe ser, y RN-20.1 solo exige que no esté vacía —y su trazabilidad lista solo
   CU-02—. Si el registro va a exigir algo más, se escribe la RN antes (EC-80.2). Ver
   `05-estructura-y-clases.md` §3.2.
4. **¿Puede una clase de `Domain` lanzar `DomainException`, o solo un manejador de `Application`?**
   EC-50.5 habla del incumplimiento «detectado en un manejador de `Application`», pero
   `DomainException` vive en `Tfg.Domain.Common`. Decide la firma de `UserRules` y de todas las
   reglas de `Domain` que vengan después. Ver `05-estructura-y-clases.md` §3.2.

## Hallazgos señalados, no corregidos

Cosas del repositorio y de `docs/` que aparecieron al escribir los documentos 5 a 8. **Ninguna está
tocada**; cada una queda documentada donde corresponde, con la comprobación que la respalda.

| Qué | Dónde se explica | Gravedad |
|---|---|---|
| Seis patrones de LaTeX del `.gitignore` (`.aux`, `.log`, …) no ignoran nada: les falta el `*` | `08` §2.2 | Real, comprobada |
| `docs/memoria.synctex.gz` está versionado; su regla de ignorado apunta a `Documentacion/`, ruta que ya no existe | `08` §2.3 | Real, comprobada |
| El cuadro de `ef: migrations add` sugiere un nombre en español (`AnadirTablaLayouts`), contra la convención de `CLAUDE.md` | `08` §3.2 | Menor, induce a error |
| `Backend/obj/` y `Backend/src/obj/` no deberían existir; uno contiene la errata `Insfraestructure` | `06` §4.2 | Cosmética |
| `appsettings.Development.json` repite el bloque `Logging` sin cambiar nada: hoy no hace nada | `06` §6.2 | Cosmética |
| `shadcn`, `tailwindcss` y `@tailwindcss/vite` están en `dependencies` en vez de `devDependencies` | `07` §1.3 | Cosmética |
| `dbaeumer.vscode-eslint` se recomienda en `.vscode/extensions.json`, pero el proyecto usa oxlint | `08` §3.1 | Cosmética |
| RN-10.1 exige unicidad de `username` **ignorando mayúsculas**, pero `UserConfiguration.cs:41` declara un índice único sensible a mayúsculas: `Alan` y `alan` conviven | `05` §3.3 | Real, comprobada |
| La post-condición 3 de CU-01 dice que el registro deja al usuario con sesión iniciada; la tarjeta `CU-01` del backlog dice lo contrario. La especificación y el plan se contradicen | `05` §3.3, `10` | Real, comprobada |
| RN-30 y RN-40 no definen ningún código de error, pero CU-15 y CU-17 necesitan uno para «no existe» | `05` §4, ejemplos A y C | Real, comprobada |

**Corregido, no señalado:** el documento `05` daba por hecho el patrón `Result<T>` en sus cinco
manejadores de ejemplo. EC-50.5 se reescribió después (los incumplimientos de `RN-NN` se **lanzan**
como `DomainException`) e INF-02 lo implementó, así que ahí no había un hallazgo del repositorio sino
un apunte desactualizado: se ha reescrito.

## Huecos de especificación que el roadmap saca a la luz

Al ordenar el trabajo aparecen cinco sitios donde **hay que escribir diseño antes que código**
(EC-70.3), y uno donde falta un caso de uso para algo que sí hay que implementar:

| Qué falta | Dónde se necesita | Decena de RN libre |
|---|---|---|
| Ningún `CU-NN` cubre el **endpoint de refresco** de RN-20.4 | Fase 1 | — |
| Listas de la compra: sin CU y sin RN | Fase 6 | RN-50 |
| Suscripción a sitios y scraping: sin CU y sin RN | Fase 7 | RN-60 |
| Escaneo de precios y recomendador: sin CU | Fases 8 y 9 | — |
| Recetas por IA: sin CU **y sin diseño de datos** (TO-DO de `arquitectura-de-datos.md`) | Fase 10 | — |
| Ruta sobre el plano: sin CU **y sin diseño de datos** (mismo TO-DO) | Fase 11 | — |
