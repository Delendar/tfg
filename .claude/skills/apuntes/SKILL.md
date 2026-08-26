---
name: apuntes
description: Crea y mantiene `apuntes/`, el corpus de material didáctico del proyecto: documentos largos y numerados que explican en profundidad una parte del sistema (código, arquitectura, ficheros de configuración, decisiones) o que planifican el trabajo (roadmap, backlog kanban). Úsala siempre que el autor pida una explicación pedagógica de algo del proyecto —«explícame X», «necesito entender Y», «compórtate como un profesor», «enséñame cómo funciona», «hazme un mockup de», «para qué sirve Z»— y siempre que pida un roadmap, un backlog, un plan de implementación o un orden de trabajo. También si dice «apuntes», «material de estudio», «documento explicativo» o pide crear ficheros de explicación en una carpeta aparte. No la confundas con `informacion-desarrollo`, que añade entradas breves al diario `docs/información_desarrollo.md`: esta skill produce documentos extensos y numerados en `apuntes/`, una carpeta versionada con el resto del repositorio, con índice, verificación empírica y preguntas de autocomprobación. Si el encargo es enseñar algo con detenimiento y el resultado va a ocupar más de una pantalla, es esta.
---

# Apuntes: material didáctico del proyecto

`apuntes/` es la carpeta donde vive el material de estudio del autor sobre su propio proyecto.
**Se versiona con el resto del repositorio** —para poder consultarla desde cualquier máquina— pero
**no es documentación del proyecto**: `docs/` manda sobre cualquier cosa escrita aquí, y eso se dice
explícitamente en la cabecera de cada documento.

Esa distinción hay que sostenerla activamente: al vivir en el repositorio, estos documentos se
parecen a `docs/` sin serlo. Nada de lo que se escriba aquí obliga al código.

Existe porque hay preguntas que la documentación de diseño no responde —*por qué* el arranque tiene
dos fases, *qué* pasa de verdad en una inyección de dependencias, *en qué orden* conviene
implementar— y que responderlas dentro de `docs/` lo contaminaría. Los apuntes son el sitio donde se
puede explicar despacio, repetir lo que ya está dicho en otro sitio y equivocarse en voz alta.

Hay dos tipos de documento y comparten envoltorio (numeración, índice, cabecera, disciplina de
verificación); solo cambia el molde interno:

- **Pedagógico** — explica algo que ya existe: código, configuración, un concepto, una decisión.
- **De planificación** — ordena lo que aún no existe: roadmap, backlog, criterios de secuencia.

## El principio que sostiene todo lo demás

**Nada se afirma sin comprobarlo contra el repositorio.** Es lo que separa unos apuntes útiles de
una explicación genérica de ASP.NET que el autor podría leer en cualquier blog. El valor está en que
cada afirmación se refiere a *este* código, en *este* estado, con *estas* decisiones ya tomadas.

En la práctica:

- Antes de explicar un fichero, léelo entero. Cita rutas con `fichero.cs:línea`.
- Antes de afirmar que algo está ignorado, corre `git check-ignore -v <ruta>`. Antes de afirmar que
  algo no está versionado, corre `git ls-files`. Antes de decir que compila, compílalo.
- Antes de relacionar un `CU-NN` con sus `RN-NN.N`, **extrae la relación de los enlaces reales** de
  `docs/especificacion-funcional.md`. Reconstruirla de memoria produce errores plausibles, que son
  los peores.
- Si algo **no está decidido** en `docs/`, dilo y explica las opciones con sus contrapartidas. No lo
  resuelvas por tu cuenta: **EC-80.2** prohíbe inventar reglas de negocio y **EC-70.3** exige que el
  diseño se escriba antes que el código. Un apunte que inventa una regla la convierte en verdad a
  ojos del autor seis meses después.

Cuando una comprobación desmiente una premisa del autor —incluida una que él mismo haya enunciado al
pedir el trabajo—, corrígela en el documento y dilo también en la respuesta, con la comprobación
delante. Es lo más valioso que produce esta skill.

## Antes de escribir

**Acota el alcance solo si dos lecturas razonables llevan a trabajos distintos.** Un encargo de este
tipo suele tener una ambigüedad de tamaño (¿todo el sistema o solo esta parte?, ¿cuánto detalle?,
¿incluye frontend?) que cuesta una pregunta y ahorra rehacer cuarenta páginas. Usa `AskUserQuestion`
con opciones concretas y una recomendación en la primera. Si la ambigüedad no cambia el trabajo,
elige tú y dilo en una frase.

**Arranque, solo la primera vez que exista la carpeta:** crear `apuntes/`. No hay nada que añadir
al `.gitignore` — al contrario: si alguna vez aparece ahí un patrón que la cace, hay que quitarlo,
porque estos documentos van al repositorio a propósito.

Ojo con la forma del patrón si te encuentras uno: `apuntes/` sin barra inicial coincide con
**cualquier** directorio de ese nombre a cualquier profundidad, incluido el de esta propia skill en
`.claude/skills/apuntes/`. Está comprobado en este repositorio. Un patrón anclado a la raíz se
escribe `/apuntes/`.

## Numeración y nombres

`NN-nombre-en-kebab.md`, dos dígitos, empezando en `01`. `00-indice.md` está reservado al índice.

**Nunca renumeres un documento existente**: el autor ya lo referencia. Un documento nuevo toma el
siguiente número libre, y da igual que temáticamente encaje en medio — el índice es quien pone
orden, no el número de fichero.

Un mockup de código va con la extensión del lenguaje (`03-Program.futuro.cs`), no `.md`, para que se
resalte la sintaxis. Si el fichero se parece a algo que el compilador podría intentar compilar,
**abre con un aviso en comentario** de que no pertenece a ningún proyecto y no compila, y verifica
con un `dotnet build` que efectivamente no ha entrado en la solución.

## Molde de un documento pedagógico

````markdown
# Título

> Documento N de los apuntes. **No es documentación del proyecto**: `docs/` manda. [Una frase con
> la pregunta concreta que responde este documento.]

---

## 0. El problema

[Antes de enseñar el mecanismo, el problema que resuelve. Sin esto el lector memoriza; con esto,
entiende.]

## 1..N. Secciones

[Cada sección abre planteando qué se necesitaba resolver, y solo después enseña cómo. El código real
del repositorio, citado y anotado. Diagramas ASCII donde la relación sea espacial o temporal.]

> **El error típico:** [...]

## Preguntas de autocomprobación

<details>
<summary><b>1.</b> [Pregunta]</summary>

[Respuesta que explica el porqué, no solo el qué.]
</details>
````

Lo que hace que este molde funcione:

- **El problema antes de la solución.** Es la diferencia entre enseñar y dictar.
- **«El error típico» marca fallos silenciosos**: los que compilan, arrancan y no hacen lo que
  crees. Son los que de verdad merecen un apunte; los que dan error se descubren solos.
- **Las preguntas de autocomprobación se responden razonando, no recitando.** Una buena pregunta es
  la que obliga a conectar dos secciones distintas del documento. Plegadas con `<details>` para que
  el lector intente antes de mirar.
- **Enlaces relativos entre apuntes** (`[`04-sessions-vs-jwt.md`](./04-sessions-vs-jwt.md) §5`) y
  absolutos desde la raíz hacia `docs/`. Ojo: muchos enlaces ya escritos en `docs/` apuntan a
  `/Documentacion/...`, ruta que ya no existe; si tocas uno, corrígelo.

## Molde de un documento de planificación

Un roadmap que sea una lista de tareas no enseña nada y envejece a la primera. Lo que se aprende son
los **criterios**, porque sobreviven cuando el plan cambia.

````markdown
# Título

> Documento N de los apuntes. **No es documentación del proyecto.**

## 0. Antes del orden, los criterios

[Las fuerzas que obligan a que A vaya antes que B, cada una con un ejemplo real del proyecto. Todas
las decisiones de orden de abajo deben poder justificarse con una de ellas.]

## 1. De dónde partes

[Tabla «ya está / todavía no está», verificada contra el repositorio, no contra `CLAUDE.md`.]

## 2. Las fases

[Cada fase: **por qué aquí**, qué contiene, orden interno cuando no sea el numérico, y **termina
cuando** — algo demostrable y verificable.]

## 3. El punto de corte

[Qué se recorta si falta tiempo, y en qué orden. Esta decisión sale mejor tomada en frío.]

## 4. Errores de secuencia que vas a estar tentado de cometer

[Los cómodos en el momento y caros después.]

## Preguntas de autocomprobación
````

El backlog es su documento hermano: mismas tarjetas, formato operativo.

````markdown
### `ID` Título
**Fase** · **Talla** · **Depende de:** …
**Reglas:** las RN que implementa
**Toca:** ficheros o directorios principales
**Hecho cuando:**
- [ ] [criterios comprobables, no «implementado X»]
````

Requisitos del backlog:

- **Una tarjeta por caso de uso**, más las de infraestructura, especificación y frontend que hagan
  falta. Las dependencias se declaran; sin ellas el tablero no sirve.
- **Los casos de uso que aún no existen se marcan como provisionales** (`CU-24*`) y llevan delante
  una tarjeta de especificación que bloquea su épica. Programar sin CU escrito es inventar reglas.
- **Definición de «Hecho» atada a los comandos reales del repositorio** —`dotnet build` sin avisos,
  `npm run lint` limpio, `dotnet test` si la tarjeta tenía tests **obligatorios por EC-60.1**, y la
  verificación anotada en `docs/registro-de-verificacion.md`— más el cierre de trazabilidad CU↔RN.
- **Marcar las tarjetas que añaden dependencias** (EC-80.3: ninguna sin aprobación explícita, ni
  siquiera las ya decididas en `stack_tech.md` — decidido no es aprobado para instalar) y las que
  llevan tests obligatorios (EC-60.1, y **solo** esas: EC-60.3 prohíbe añadir tests por iniciativa
  propia).

## Hallazgos: se señalan, no se corrigen

Explicando código aparecen cosas mal: patrones de `.gitignore` que no ignoran nada, artefactos
versionados, dependencias en la sección equivocada, ejemplos que contradicen una convención.

**No las arregles.** **EC-80.4** prohíbe tocar código ajeno al cambio, y el encargo era explicar.
En su lugar:

1. Explícala donde toque, **con la comprobación que la respalda**, no como sospecha.
2. Anótala en la tabla de hallazgos del índice: qué, dónde se explica, gravedad —distinguiendo lo
   real y comprobado de lo cosmético.
3. Menciona las importantes en la respuesta y **ofrece arreglarlas** como trabajo aparte.

Un hallazgo sin comprobar no se escribe. «Creo que este patrón no funciona» no vale; `git
check-ignore -v` dando un resultado vacío, sí.

## El índice

`00-indice.md` se actualiza **en el mismo turno** en que se crea o cambia un documento. Contiene:

- **Orden de lectura**: tabla con número, enlace y *la pregunta que responde* cada documento —no un
  resumen. Debajo, una o dos frases sobre qué documentos dependen de cuáles.
- **Cómo están escritos**: las convenciones del corpus, para que el autor sepa qué esperar.
- **Lo que falta decidir**: los puntos que los apuntes sacaron a la luz y que por EC-70.3 deben
  escribirse en el diseño antes que en el código.
- **Hallazgos señalados, no corregidos**: la tabla de arriba.

**Trampa comprobada:** si el índice anuncia dónde irá algo futuro («irá en `06-roadmap.md`»), ese
número puede quedar ocupado por otra cosa y la línea se queda mintiendo. Al crear un documento,
revisa si el índice predecía algo sobre esa numeración.

## Mecánica de escritura

**Escribe los documentos con la herramienta `Write`, no con heredocs de Bash.** Está comprobado dos
veces en este proyecto: un heredoc con markdown largo en español, con acentos, comillas, tildes
invertidas y caracteres de dibujo de caja, falla con `unexpected EOF while looking for matching`.
Bash sigue siendo la herramienta correcta para leer, buscar y para retoques quirúrgicos.

Si un documento sale truncado, no lo reescribas entero: escribe el resto en el directorio de
*scratchpad* y añádelo con `cat >> `. Después **comprueba** el número de líneas y que están todas
las secciones que pretendías.

## Antes de dar el trabajo por terminado

1. `git status --short` — deben aparecer los ficheros de `apuntes/` que has creado o cambiado, y
   **nada más**. Cualquier otro fichero modificado significa que se ha escrito donde no debía: los
   hallazgos se señalan, no se corrigen.
2. `git check-ignore -v apuntes/<fichero-nuevo>` — debe **no** devolver nada. Si devuelve una regla,
   los apuntes han vuelto a quedar fuera del repositorio y hay que quitarla.
3. Si has creado un mockup con extensión de código, `dotnet build tfgapp.sln` para confirmar que no
   ha entrado en la solución.
4. El índice, al día.
5. **Proponer el commit.** Los apuntes solo son útiles fuera de casa si llegan al remoto, así que el
   trabajo no está entregado del todo mientras siga sin confirmar. Ofrécelo al terminar y hazlo
   cuando el autor lo confirme —nunca por iniciativa propia—, con mensaje en español como el resto
   del historial: qué documentos se añaden y qué cubren, no «actualizar apuntes».

## Qué reportar al autor

En prosa, no en lista de ficheros creados: **el hallazgo o la corrección de premisa más importante
va primero**, con la comprobación delante. Después, una tabla corta de qué cubre cada documento
nuevo. Cierra con lo que queda abierto: decisiones pendientes, ofertas de arreglo, trabajo aplazado.

Si el autor aplazó algo expresamente, **no lo hagas** y déjalo anotado en el índice como pendiente.
Cuando llegue el momento, vuelve a preguntar el alcance antes de empezar: un roadmap del sistema
entero y uno de un módulo son documentos distintos, y la diferencia se paga entera si se acierta
tarde.
