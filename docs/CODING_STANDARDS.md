# Estándares de código

Fuente única de las reglas de código del proyecto. Lo que aquí se enuncia no se repite en ningún
otro documento: [CLAUDE.md](/CLAUDE.md) y [file_structure.md](/docs/file_structure.md) enlazan aquí
donde antes describían.

El documento sirve a dos lectores. Al desarrollador, que necesita una convención estable. Y a los
agentes de IA que escriben código en el repositorio, que necesitan además que la regla sea
imperativa y quepa en una frase. De ahí la forma: enunciado, justificación breve y un campo
**Verificación** que dice si la comprueba la máquina o una persona.

Las reglas se citan por su identificador, igual que las `RN-NN` de
[logica-de-negocio.md](/docs/logica-de-negocio.md): «incumple EC-40.1» en una revisión de código o
en un mensaje de commit.

```
EC-10  Principios generales          EC-50  Errores y validación
EC-20  Nomenclatura y formato        EC-60  Tests
EC-30  Comentarios y documentación   EC-70  Trazabilidad
EC-40  Arquitectura y límites        EC-80  Trabajo asistido por LLM
```

Origen: [especificación del 2026-08-12](/docs/superpowers/specs/2026-08-12-coding-standards-design.md).

---

## EC-10 Principios generales

### EC-10.1 La especificación manda sobre el código

Si el código necesita algo que el diseño no contempla, se corrige antes el diseño y después se
implementa.

**Por qué:** es un TFG. La memoria se defiende sobre los documentos de diseño; un código que se
adelanta a ellos convierte la documentación en una crónica desfasada.

**Verificación:** manual.

### EC-10.2 Ninguna abstracción sin dos usos reales

No se crean interfaces, capas de indirección ni genéricos para un único caso de uso. La abstracción
llega cuando aparece el segundo consumidor, no antes.

**Por qué:** el proyecto ya renuncia deliberadamente a `IRepository<T>` y a MediatR. Una abstracción
especulativa cuesta tiempo de plazo y hay que defenderla en la memoria.

**Verificación:** manual — revisión de código.

### EC-10.3 Identificadores en inglés, comentarios en español

Los nombres de tipos, métodos, variables, tablas, ficheros y **segmentos de URL** van en inglés.
Los comentarios, los `///` y la documentación van en español.

Los segmentos de URL van además en `kebab-case` y en plural para las colecciones:
`/api/shopping-lists`, `/api/layouts/{id}/upvotes`.

**Por qué:** es la convención de facto ya establecida en `User.cs` y `Argon2PasswordHasher.cs`, y
la que separa el código —que se lee en el idioma de sus librerías— de la memoria, que se entrega en
español.

Una ruta HTTP es además un identificador público y permanente: `/api/shopping-lists` se lee igual
que la tabla `shopping_lists` y que el `ShoppingListsController` que la sirve, mientras que
`/api/listas-de-la-compra` obligaría a traducir en cada frontera. Cambiarlo con los controladores
ya escritos es cambiar otros tantos contratos públicos.

**Verificación:** manual.

### EC-10.4 Leer el documento de diseño antes de escribir

Antes de implementar una funcionalidad se lee su caso de uso en
[especificacion-funcional.md](/docs/especificacion-funcional.md) y las reglas que invoca en
[logica-de-negocio.md](/docs/logica-de-negocio.md).

**Por qué:** el diseño ya resolvió decisiones que el código no debe volver a tomar por su cuenta.

**Verificación:** manual.

---

## EC-20 Nomenclatura y formato

### EC-20.1 Sin tabulaciones

La indentación es siempre con espacios.

**Por qué:** mezclar ambas rompe el alineamiento según la configuración de cada editor.

**Verificación:** automática — `indent_style = space` en `.editorconfig`.

### EC-20.2 Ninguna variable, parámetro ni importación sin usar

**Por qué:** un elemento sin usar es código muerto que sobrevive a la refactorización que debió
borrarlo, y engaña al siguiente lector sobre lo que el fichero necesita.

**Verificación:** automática — `CS0219` e `IDE0059` como error en `.editorconfig`;
`no-unused-vars` y `typescript/no-unused-vars` como error en `.oxlintrc.json`. `IDE0005` (using
innecesario) exige `GenerateDocumentationFile`, que `Directory.Build.props` activa.

### EC-20.3 El punto y coma cierra cada instrucción

En TypeScript se escribe `;` al final de cada instrucción, sin depender de la inserción automática.

**Por qué:** la inserción automática de punto y coma tiene casos de borde reales —una línea que
empieza por `(` o `[` se une a la anterior— y no depender de ella elimina la clase entera de fallo.

**Verificación:** manual. oxlint **no implementa** `semi` ni `quotes`: deja el formato a un
formateador, que este proyecto no incorpora. Es una de las dos reglas de EC-20 que ninguna
herramienta del repositorio comprueba.

### EC-20.4 Los campos privados llevan prefijo de barra baja

`_privateField`. Las constantes y los campos `static readonly` son `PascalCase` con independencia
de su visibilidad, como ya hace `Argon2PasswordHasher`.

**Por qué:** distingue de un vistazo el estado de la instancia de los parámetros y locales, sin
recurrir a `this.`.

**Verificación:** automática — `dotnet_naming_rule` en `.editorconfig`, con
`dotnet_diagnostic.IDE1006.severity = error`. Sin esa segunda línea las reglas de nomenclatura se
definen pero no se evalúan durante la compilación.

### EC-20.5 Los booleanos se prefijan con `is`, `has`, `should` o `can`

Se elige el que mejor describa el caso. Ejemplo existente: `User.IsVerified`.

**Por qué:** un booleano sin prefijo (`verified`, `active`) se lee igual que un sustantivo y obliga
a mirar el tipo para saber qué es.

**Verificación:** manual.

✓ `isActive`, `hasPendingChanges`, `canEditLayout`, `shouldPurge`
✗ `active`, `pendingChanges`, `editable`, `purge`

### EC-20.6 Un tipo público por fichero, con el mismo nombre

`Layout.cs` contiene `Layout`. Los tipos auxiliares privados de ese tipo pueden acompañarlo, como
`Argon2Parameters` dentro de `Argon2PasswordHasher.cs`.

**Por qué:** hace que el árbol de ficheros sea un índice fiable de los tipos.

**Verificación:** manual.

### EC-20.7 La línea no pasa de 100 columnas

**Por qué:** permite dos ficheros en paralelo en una pantalla normal y hace legibles los diff.

**Verificación:** automática en el editor (`max_line_length = 100` en `.editorconfig`); ningún
analizador la impone en la compilación.

### EC-20.8 El tamaño del fichero es un síntoma, no un error

Orientativamente, 300 líneas en C# y 200 en `.tsx`. Superarlo no rompe nada: es la señal de que el
fichero hace demasiadas cosas y conviene mirarlo.

**Por qué:** un umbral duro invita a partir ficheros de forma artificial para cumplirlo.

**Verificación:** manual.

### EC-20.9 El vocabulario del dominio es obligatorio y no admite sinónimos

Plano → `Layout`. Punto de venta → `PointOfSale`. Nunca `Store`, `Map` ni `Plan`. Sin abreviaturas
fuera del glosario de [diseño-tfg.md](/docs/dise%C3%B1o-tfg.md).

**Por qué:** la trazabilidad entre memoria, casos de uso y código depende de que la misma cosa se
llame igual en los tres sitios.

**Verificación:** manual.

### EC-20.10 Modo estricto obligatorio

`"strict": true` en TypeScript y `<Nullable>enable</Nullable>` en C#.

**Por qué:** sin ellos, `null` y `any` se propagan silenciosamente hasta fallar en ejecución.

**Verificación:** automática — `tfgweb/tsconfig.app.json` y `Backend/Directory.Build.props`.

### EC-20.11 Prohibido `any` salvo que sea indispensable

La excepción exige un comentario en la misma línea que justifique el motivo.

**Por qué:** un `any` desactiva el sistema de tipos justo donde alguien decidió no pensar el tipo.

**Verificación:** automática — `typescript/no-explicit-any` como error en `.oxlintrc.json`.

### EC-20.12 Convenciones de forma por lenguaje

| Aspecto | TypeScript | C# |
|---|---|---|
| Indentación | 2 espacios | 4 espacios |
| Constantes | `SCREAMING_SNAKE_CASE` | `PascalCase` |
| Declaración | `const` preferente, `let` si hay reasignación, **nunca `var`** | `var` permitido cuando el tipo es evidente en la línea |
| Cadenas | Comilla simple; doble solo si la cadena contiene una comilla simple | Comilla doble (impuesto por el lenguaje) |
| Identificadores | `camelCase` | `PascalCase` |

Los atributos JSX conservan la comilla doble, que es la convención universal del formato y la que
generan tanto Vite como la CLI de shadcn.

En PostgreSQL, `snake_case`, generado automáticamente por `EFCore.NamingConventions`. La
serialización JSON entre backend y frontend emplea `camelCase`, que es el comportamiento por
defecto de ASP.NET Core: no se configura nada para obtenerlo.

**Por qué:** la divergencia en `var` es deliberada. En TypeScript es un defecto heredado con ámbito
de función y prohibirlo es correcto; en C# es inferencia de tipos idiomática que el código
existente usa sistemáticamente. Son dos reglas distintas que comparten palabra.

**Verificación:** automática para `no-var`, `prefer-const` e indentación; manual para
`SCREAMING_SNAKE_CASE` y para el estilo de comillas (ver EC-20.3).

### EC-20.13 Los colores salen de los tokens del tema, nunca del marcado

Ningún componente escribe un color literal —`#42EAFF`, `rgb(…)`, `oklch(…)`— ni utilidades de color
de la paleta de Tailwind como `bg-sky-400`. Se usan los tokens semánticos declarados en
`tfgweb/src/index.css`: `bg-primary`, `text-muted-foreground`, `border-border`, `bg-destructive`.
Si hace falta un color que ningún token cubre, se añade primero el token.

**Por qué:** un tema con una sola fuente es lo que permite el modo claro y oscuro y que la CLI de
shadcn regenere sus componentes sin perder el aspecto.

**Verificación:** manual — buscar literales de color y utilidades de color de Tailwind bajo
`tfgweb/src/`. `components/ui/` queda excluido: lo genera la CLI.

### EC-20.14 La base es neutra; la paleta es para los detalles

El fondo y el texto corriente son los neutros por defecto de shadcn: blanco con texto casi negro en
modo claro, gris muy oscuro con texto casi blanco en modo oscuro. **Glowing Horizon**
(`utiles/glowing_horizon_palette.jpg`) no se usa para superficies ni para cuerpos de texto: queda
para los detalles —bordes, botones, símbolos y los textos que actúan como enlace o acción, del tipo
«Mostrar más»—.

| Papel | Hex | OKLCH |
|---|---|---|
| Principal (naranja pastel) | `#FFB343` | `oklch(0.821 0.151 72.8)` |
| Complementario 1 | `#42EAFF` | `oklch(0.862 0.135 207.5)` |
| Complementario 2 | `#4272FF` | `oklch(0.600 0.216 265.8)` |
| Complementario 3 | `#FF7E42` | `oklch(0.732 0.173 43.7)` |

Los cuatro son colores claros, así que **sirven como relleno con texto oscuro encima, no como color
de texto sobre blanco**. De ahí que el acento se desdoble en dos claridades según el modo:

| Uso | Modo claro | Modo oscuro |
|---|---|---|
| Texto corriente y fondo | neutros por defecto de shadcn | neutros por defecto de shadcn |
| Relleno de botón | `#FFB343` con texto oscuro (8.6:1) | `#FFB343` con texto oscuro (8.6:1) |
| Texto interactivo («Mostrar más») | `oklch(0.580 0.216 265.8)` = `#3D6BF8` (4.5:1) | `oklch(0.660 0.216 265.8)` = `#5286FF` (4.5:1) |
| Borde o símbolo decorativo | cualquiera de los cuatro | cualquiera de los cuatro |
| Borde, anillo de foco o icono que indica estado | variante oscurecida, mínimo 3:1 — el ámbar exige bajar a `oklch(0.675 0.151 72.8)` | color original |

El azul es el elegido para el texto interactivo porque es el único de los cuatro que sigue
leyéndose como sí mismo tras oscurecerlo: el ámbar a 4.5:1 se convierte en `#AC6600`, un marrón que
ya no parece el color de la marca.

**Por qué:** los tres primeros colores de la paleta rondan 1.8–2.5:1 sobre blanco. Usarlos como
texto pequeño incumpliría el requisito de accesibilidad con el que
[stack_tech.md](/docs/stack_tech.md) justifica la elección de shadcn/ui, y lo haría en la parte de
la interfaz que más se lee. Reservarlos para relleno y decoración aprovecha justo donde son fuertes:
sobre el gris oscuro del modo noche rinden entre 6:1 y 10.5:1.

Nota de estado: `index.css` conserva todavía el tema que dejó la CLI —su `--primary` está en el eje
cian-azul, no en el naranja principal—. Reasignar los tokens a esta tabla es trabajo de maquetación
pendiente, no de esta regla.

**Verificación:** manual — comprobar el ratio de contraste al introducir un color de la paleta en
texto, borde de estado o anillo de foco.

---

## EC-30 Comentarios y documentación

### EC-30.1 `///` en español en todo miembro público de `Domain` y `Application`

**Por qué:** son las dos capas que la memoria cita y las únicas cuya API se consume desde fuera de
su propio ensamblado.

**Verificación:** automática — `CS1591` como error en `.editorconfig`, restringido a
`Backend/src/Tfg.Domain/**` y `Backend/src/Tfg.Application/**`. En `Api`, `Infrastructure` y los
proyectos de test está desactivado a propósito.

### EC-30.2 El comentario explica el porqué, nunca parafrasea la línea

**Por qué:** el *qué* ya lo dice el código, y un comentario que lo repite se queda obsoleto sin que
nadie lo note.

**Verificación:** manual.

```csharp
// ✗ Parafrasea la línea.
// Comprueba si el hash coincide.
return CryptographicOperations.FixedTimeEquals(parameters.Hash, candidate);

// ✓ Explica una decisión que el código no puede contar por sí mismo.
// Comparación en tiempo constante frente a ataques de temporización.
return CryptographicOperations.FixedTimeEquals(parameters.Hash, candidate);
```

### EC-30.3 `<remarks>` para las decisiones no evidentes

Cuando una implementación se aparta de lo esperable, el motivo va en `<remarks>` sobre el tipo.
Referencia existente: la justificación del formato PHC en `Argon2PasswordHasher`.

**Por qué:** es la información que se pierde primero y la que más cara sale de reconstruir.

**Verificación:** manual.

### EC-30.4 El código que implementa una regla de negocio cita su `RN-NN`

**Por qué:** es el enlace que convierte la trazabilidad del diseño en algo comprobable desde el
código. Ver EC-70.

**Verificación:** manual.

```csharp
// ✓
/// <summary>Tamaño del salt en bytes. RN-SEG-01: mínimo 16.</summary>
private const int SaltSize = 16;
```

### EC-30.5 Prohibido el código comentado y los `TODO` sin fecha

Lo que sobra se borra: para eso está el control de versiones. Un `TODO` lleva fecha y, si procede,
el `CU` que lo cerrará.

**Por qué:** el código comentado no se compila ni se prueba, así que envejece mal y nadie se atreve
a borrarlo. Un `TODO` sin fecha es indistinguible de un abandono.

**Verificación:** manual.

```csharp
// ✓ Referencia existente en Program.cs.
// TODO: AddAuthentication().AddJwtBearer(...) + app.UseAuthentication() al
// implementar CU-02 (inicio de sesión) y los tokens de refresco.
```

---

## EC-40 Arquitectura y límites

Esta decena **enuncia y enlaza**; la estructura completa está en
[file_structure.md](/docs/file_structure.md) y su justificación en
[stack_tech.md](/docs/stack_tech.md).

### EC-40.1 `Tfg.Domain` no referencia infraestructura

Ningún fichero de `Tfg.Domain` contiene `using Microsoft.EntityFrameworkCore` ni referencia paquete
alguno de persistencia, red o serialización. Su `.csproj` no tiene ningún `PackageReference`.

**Por qué:** es la frontera que hace verificables las reglas de negocio sin base de datos. Si se
cruza, la Clean Architecture deja de aportar nada.

**Verificación:** manual — revisar `Tfg.Domain.csproj` en cada cambio.

### EC-40.2 Los controladores no contienen lógica

Un controlador valida la entrada, invoca el manejador de `Application` y traduce el resultado a
HTTP. Nada más.

**Por qué:** la lógica que vive en un controlador solo se puede probar levantando el servidor.

**Verificación:** manual.

### EC-40.3 Un módulo de `features/` no importa del interior de otro

Dentro de la propia funcionalidad se usan rutas relativas. Si dos funcionalidades necesitan lo
mismo, ese elemento asciende a `components/common/`, `hooks/` o `lib/`.

**Por qué:** es lo que evita que el monolito modular degenere en un monolito sin más.

**Verificación:** automática — `no-restricted-imports` sobre el patrón `@/features/*/**` en
`.oxlintrc.json`. `src/app/**` está exento porque el enrutador compone las páginas de todas las
funcionalidades.

### EC-40.4 El estado de servidor vive en TanStack Query, nunca en Zustand

Planos, listas, precios y puntos de venta se consultan con hooks situados en `features/<x>/api/`.
Los stores de Zustand contienen exclusivamente estado de cliente.

**Por qué:** duplicar el estado de servidor en un store obliga a sincronizar a mano invalidaciones,
recargas y estados de carga que la caché de la librería ya resuelve.

**Verificación:** manual.

### EC-40.5 Toda dependencia externa entra como interfaz en `Application/Common/Interfaces/`

Scraping, Google Maps, IA, hashing y persistencia se declaran como puerto en `Application` y se
implementan en `Infrastructure`.

**Por qué:** es lo que permite que `Application` se pruebe sin red ni base de datos, y lo que
mantiene la regla de dependencias `Api → Application → Domain`.

**Verificación:** manual.

### EC-40.6 Un caso de uso, un directorio nombrado por su caso de uso

`Application/Users/RegisterUser/` contiene el manejador de CU-01, su petición y su respuesta.

**Por qué:** hace que la correspondencia entre la especificación funcional y el árbol de ficheros
se pueda comprobar mirando.

**Verificación:** manual.

### EC-40.7 El refresco del token vive solo en `lib/api-client.ts`

El envoltorio de `fetch` es el único punto que intercepta un 401, renueva el token y reintenta la
petición. Ningún componente ni hook de funcionalidad lo hace por su cuenta.

**Por qué:** repartir esa lógica produce reintentos simultáneos y sesiones que se cierran solas.

**Verificación:** manual.

### EC-40.8 La hora se obtiene de `TimeProvider`, nunca de `DateTime.UtcNow`

Todo código de `Application` e `Infrastructure` que necesite el instante actual recibe
`TimeProvider` por constructor y llama a `GetUtcNow()`.

**Por qué:** `DateTime.UtcNow` es una dependencia oculta del reloj del sistema. Con ella, probar que
una sesión caduca a los 30 días exige esperar 30 días; con `TimeProvider`, la prueba adelanta el
reloj. Lo necesitan RN-20.3, RN-20.4, RN-30.3 y RN-70.4.

**Verificación:** manual.

---

## EC-50 Errores y validación

### EC-50.1 Los errores de la API se devuelven como `ProblemDetails`

Formato RFC 7807, con el código definido en la regla de negocio
(`ERROR_EMAIL_ALREADY_EXISTS`, `ERROR_EMAIL_INVALID`) en el cuerpo de la respuesta.

El código viaja en la extensión de primer nivel `code`, nunca en `type` —que RFC 7807 reserva para
un URI— ni en `title`, que es el texto legible que esta misma regla prohíbe interpretar.

Tres códigos no pertenecen a ninguna regla de negocio porque son fallos de la capa de transporte:
`ERROR_UNAUTHENTICATED` (401, falta el token o no es válido), `ERROR_FORBIDDEN` (403, identificado
pero el recurso no le pertenece) y `ERROR_INTERNAL` (500, fallo imprevisto; el cuerpo nunca incluye
la traza ni el mensaje de la excepción).

**Por qué:** el frontend decide el mensaje a partir del código, sin interpretar cadenas de texto
que cambian al traducirlas.

**Verificación:** manual. `Program.cs` ya registra `AddProblemDetails()` y `UseExceptionHandler()`.

### EC-50.2 Ninguna excepción se captura y se descarta en silencio

Un `catch` vacío está prohibido. O se maneja, o se registra, o se deja subir.

**Por qué:** un fallo tragado se manifiesta más tarde y en otro sitio, donde ya no se puede
diagnosticar.

**Verificación:** automática en TypeScript — `no-empty` con `allowEmptyCatch: false` en
`.oxlintrc.json`. Manual en C#.

### EC-50.3 La validación autoritativa es la del servidor

Los esquemas Zod de `features/<x>/schemas/` replican las mismas `RN-NN` en cliente para mejorar la
experiencia de uso, y de ellos se derivan los tipos con `z.infer`. Nunca la sustituyen.

**Por qué:** el cliente es modificable por quien lo ejecuta.

**Verificación:** manual.

### EC-50.4 Guardas al principio del método y siempre con llaves

**Por qué:** una guarda sin llaves rompe en cuanto alguien añade una segunda línea, y el error es
invisible en el diff.

**Verificación:** automática — `csharp_prefer_braces` e `IDE0011` como error en `.editorconfig`.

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

---

## EC-60 Tests

Esta decena está redactada bajo la restricción de plazo del proyecto.

### EC-60.1 Hay test obligatorio en tres sitios, y solo en tres

1. Reglas `RN-NN` implementadas en `Domain`.
2. Invariantes del plano ([diseño-tfg.md](/docs/dise%C3%B1o-tfg.md#planos-validacion)).
3. Parseo y serialización de formatos externos: la cadena PHC y el JSON del plano.

Los tres viven en los proyectos de `Backend/tests/`. No hay proyecto de tests de
`Tfg.Infrastructure` y no se va a crear: lo que pruebe código suyo —el parseo de la cadena PHC de
`Argon2PasswordHasher`— va en `Tfg.Api.IntegrationTests`, que lo alcanza a través de la referencia
de `Tfg.Api` (regla 6 de [file_structure.md](/docs/file_structure.md)).

**Por qué:** son los puntos donde un fallo es silencioso y caro de detectar. Un hash mal serializado
o un plano que valida cuando no debería no se manifiestan hasta mucho después.

**Verificación:** manual.

### EC-60.2 Hay tests prohibidos

Tests de DTOs, de la configuración fluida de EF Core, de los componentes de `components/ui/`, tests
de humo y todo test que se limite a repetir la implementación.

**Por qué:** no protegen de ningún fallo real y hay que mantenerlos en cada refactorización. Con
plazo de entrega, son coste puro.

**Verificación:** manual.

### EC-60.3 Todo lo demás se escribe solo cuando se pide de forma explícita

**Un agente no añade tests por iniciativa propia.**

**Por qué:** es la traducción directa de la restricción de plazo. Ampliar la cobertura es una
decisión del autor, no del asistente.

**Verificación:** manual.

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

---

## EC-70 Trazabilidad

### EC-70.1 El manejador nombra su caso de uso

El directorio del manejador y su comentario `///` citan el `CU-NN` correspondiente.

**Por qué:** es la mitad de código de la convención de trazabilidad del TFG; la otra mitad vive en
los documentos.

**Verificación:** manual.

### EC-70.2 Todo código que implementa una regla de negocio la cita

Ver EC-30.4.

**Verificación:** manual.

### EC-70.3 Si falta la regla, primero se añade al diseño

Cuando el código necesita una regla que no existe, se añade antes a
[logica-de-negocio.md](/docs/logica-de-negocio.md) con su trazabilidad, y después se implementa.
Al añadir un caso de uso se enlazan las `RN` que invoca; al añadir una regla se añade el `CU` a su
Trazabilidad. Los enlaces son rutas absolutas desde la raíz del repositorio
(`/docs/logica-de-negocio.md#rn-10-…`), y ambos ficheros tienen una sección `## Plantilla` al final
que fija el formato.

**Por qué:** al revés, la regla queda enunciada solo en el código y desaparece de la memoria.

**Verificación:** manual.

### EC-70.4 Los mensajes de commit van en español y citan `CU` / `RN`

**Por qué:** el historial es la crónica del desarrollo que la memoria referencia.

**Verificación:** manual.

---

## EC-80 Trabajo asistido por LLM

Decena sin equivalente en ningún otro documento del repositorio. Se aplica a cualquier agente que
escriba código aquí.

### EC-80.1 Leer el diseño y este documento antes de escribir

**Verificación:** manual.

### EC-80.2 No inventar reglas de negocio

Si falta una regla, se pregunta. No se decide por cuenta propia y se sigue adelante.

**Por qué:** una regla inventada por un asistente entra en el código sin pasar por el diseño ni por
la memoria, y nadie vuelve a cuestionarla.

**Verificación:** manual.

✗ «La contraseña necesitará un mínimo de 8 caracteres, lo doy por supuesto y lo implemento.»
✓ «RN-10 no fija longitud mínima de contraseña. ¿La añado a `logica-de-negocio.md` o existe ya en
otro sitio?»

### EC-80.3 Ninguna dependencia nueva sin aprobación explícita

**Por qué:** cada paquete es superficie que hay que justificar en la memoria y mantener hasta la
entrega.

**Verificación:** manual — revisar el diff de `package.json` y de los `.csproj`.

### EC-80.4 No reformatear ni refactorizar código ajeno al cambio en curso

**Por qué:** mezclar reformateo con cambio funcional hace irrevisable el diff y esconde el cambio
real entre ruido.

**Verificación:** manual.

### EC-80.5 Entregar el mínimo que cumple el requisito

Sin abstracción especulativa, sin opciones de configuración que nadie ha pedido, sin capas «por si
acaso». Ver EC-10.2.

**Verificación:** manual.

### EC-80.6 Declarar explícitamente lo no verificado

Si el código no se ha compilado ni ejecutado, se dice. No se afirma que funciona.

**Por qué:** es la diferencia entre una herramienta en la que se puede confiar y una que hay que
comprobar entera.

**Verificación:** manual.

✗ «Listo, el registro de usuarios ya funciona.»
✓ «Implementado CU-01. Compila; no lo he ejecutado contra la base de datos, así que la migración
está sin probar.»

### EC-80.7 No crear ficheros de documentación ni de resumen no pedidos

**Por qué:** los documentos del repositorio están enumerados y se referencian entre sí. Uno nuevo
sin pedir compite con el que ya cubría ese contenido.

**Verificación:** manual.

---

## Apéndice A: comprobación previa al commit

Sin reglas nuevas. Es la lista de las que más se incumplen sin querer.

- [ ] `dotnet build tfgapp.sln` sin avisos (EC-20.2, EC-20.4, EC-30.1, EC-50.4).
- [ ] `npm run lint` y `npm run build` en `tfgweb` (EC-20.2, EC-20.10, EC-20.11, EC-40.3).
- [ ] Los miembros públicos nuevos de `Domain` y `Application` llevan `///` en español (EC-30.1).
- [ ] El código que implementa una `RN` la cita; el manejador nombra su `CU` (EC-30.4, EC-70.1).
- [ ] Ni código comentado ni `TODO` sin fecha (EC-30.5).
- [ ] Sin dependencias nuevas no acordadas (EC-80.3).
- [ ] Sin colores literales fuera de `index.css`; la paleta solo en detalles (EC-20.13, EC-20.14).
- [ ] El mensaje de commit va en español y cita `CU` / `RN` (EC-70.4).

## Apéndice B: qué impone cada herramienta

| Regla | Mecanismo | Fichero |
|---|---|---|
| EC-20.1 Sin tabulaciones; 2 esp. TS / 4 esp. C# | `indent_style`, `indent_size` | `.editorconfig` |
| EC-20.2 Nada sin usar | `CS0219`, `IDE0059`, `IDE0005` · `no-unused-vars` | `.editorconfig`, `.oxlintrc.json` |
| EC-20.3 Punto y coma | **Ninguno** — oxlint no implementa `semi` | — |
| EC-20.4 `_campoPrivado` | `dotnet_naming_rule` + `IDE1006` | `.editorconfig` |
| EC-20.5 Booleanos `is`/`has`/`should`/`can` | No automatizable | — |
| EC-20.7 100 columnas | `max_line_length` (solo editor) | `.editorconfig` |
| EC-20.10 Modo estricto | `"strict": true` · `<Nullable>enable</Nullable>` | `tsconfig.app.json`, `Directory.Build.props` |
| EC-20.11 Sin `any` | `typescript/no-explicit-any` | `.oxlintrc.json` |
| EC-20.12 `const` sobre `let`, nunca `var` | `prefer-const`, `no-var` | `.oxlintrc.json` |
| EC-20.12 `SCREAMING_SNAKE_CASE`, comillas | No automatizable en oxlint | — |
| EC-20.13 Colores por token | No automatizable | — |
| EC-20.14 Base neutra, paleta para detalles | No automatizable — comprobar contraste a mano | — |
| EC-30.1 `///` en miembros públicos | `CS1591`, limitado a `Domain` y `Application` | `.editorconfig` |
| EC-40.3 Aislamiento entre `features/` | `no-restricted-imports` sobre `@/features/*/**` | `.oxlintrc.json` |
| EC-50.2 Sin `catch` vacío | `no-empty` (`allowEmptyCatch: false`) | `.oxlintrc.json` |
| EC-50.4 Guardas con llaves | `csharp_prefer_braces`, `IDE0011` | `.editorconfig` |
| Avisos como errores | `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` | `Directory.Build.props` |
| Ciclos de importación | `import/no-cycle` | `.oxlintrc.json` |
| Reglas de hooks y dependencias | `react/rules-of-hooks`, `react/exhaustive-deps` | `.oxlintrc.json` |

Verificación en integración continua o en hooks de git: considerada y descartada para esta
iteración. El diseño no lo impide.
