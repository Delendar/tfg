# 07 — Los ficheros de configuración del frontend

> Ficheros explicados: `package.json`, `package-lock.json`, `tsconfig.json`, `tsconfig.app.json`,
> `tsconfig.node.json`, `vite.config.ts`, `.oxlintrc.json`, `components.json`, `.env.example` y
> `.env.local`. Todos viven en `tfgweb/`.
> `.editorconfig` y `tfgweb/.gitignore` están en `08-configuracion-transversal.md`.

---

## 0. Quién lee qué

| Fichero | ¿Quién lo lee? | ¿Cuándo? | ¿Se versiona? |
|---|---|---|---|
| `package.json` | npm, Vite, TypeScript, tu editor | Instalar, arrancar, compilar | ✅ |
| `package-lock.json` | npm | `npm install` / `npm ci` | ✅ **sí, siempre** |
| `tsconfig.json` | `tsc`, el editor | Comprobación de tipos | ✅ |
| `tsconfig.app.json` | `tsc -b`, Vite (indirectamente) | Compilar `src/` | ✅ |
| `tsconfig.node.json` | `tsc -b` | Comprobar `vite.config.ts` | ✅ |
| `vite.config.ts` | Vite | `npm run dev` y `npm run build` | ✅ |
| `.oxlintrc.json` | oxlint | `npm run lint`, y el editor al escribir | ✅ |
| `components.json` | La CLI de shadcn | `npx shadcn add <componente>` | ✅ |
| `.env.example` | **Un humano** | Al clonar el repositorio | ✅ |
| `.env.local` | Vite | Arranque y compilación | ❌ **contiene claves** |

Diferencia clave frente al backend: aquí **nada se lee en tiempo de ejecución**. Todo se resuelve
durante la compilación y acaba incrustado en el paquete que se envía al navegador. Eso tiene una
consecuencia de seguridad que desarrollo en §7.

---

## 1. `package.json`

### 1.1 Los metadatos de arriba

```json
{
  "name": "tfgweb",
  "private": true,
  "version": "0.0.0",
  "type": "module",
  ...
}
```

- **`"private": true`** — impide que `npm publish` funcione. Es una red de seguridad: este paquete no
  va al registro público de npm, y sin esta línea un `npm publish` accidental subiría el código.
- **`"version": "0.0.0"`** — inerte. El versionado semántico solo importa si publicas el paquete;
  aquí es un campo obligatorio que nadie lee.
- **`"type": "module"`** — el importante. Declara que los `.js` de este paquete son **módulos ES**
  (`import` / `export`), no CommonJS (`require`). Es lo que permite que `vite.config.ts` empiece con
  `import { defineConfig } from 'vite'`.

> **La curiosidad que confunde a todo el mundo**
> `vite.config.ts` usa `path.resolve(__dirname, './src')`, y **`__dirname` no existe en módulos ES**:
> es una variable de CommonJS. Funciona porque Vite transpila su fichero de configuración antes de
> ejecutarlo y le proporciona ese apaño de compatibilidad. Si copiases esa línea a un `.ts` normal de
> `src/`, no compilaría. El equivalente moderno es
> `path.dirname(fileURLToPath(import.meta.url))`.

### 1.2 Los scripts

```json
"scripts": {
  "dev": "vite",
  "build": "tsc -b && vite build",
  "lint": "oxlint",
  "preview": "vite preview"
}
```

| Script | Qué hace |
|---|---|
| `dev` | Servidor de desarrollo con recarga en caliente. Puerto 5173 por defecto |
| `build` | **Dos pasos encadenados**, ver abajo |
| `lint` | oxlint sobre todo el proyecto, con `.oxlintrc.json` |
| `preview` | Sirve `dist/` como lo haría un servidor real. Sirve para comprobar el resultado de `build` antes de desplegar |

**`"build": "tsc -b && vite build"` es la línea más instructiva del fichero**, porque revela algo que
sorprende a mucha gente:

> **Vite no comprueba los tipos.** Nunca.
> Vite (a través de esbuild/Rolldown) se limita a **borrar** las anotaciones de tipo y empaquetar. Es
> lo que lo hace tan rápido, y significa que `npm run dev` arranca alegremente con errores de tipo en
> el código.

Por eso el script de compilación son dos comandos: `tsc -b` comprueba los tipos, y solo si termina
sin errores (`&&`) se ejecuta `vite build`. **`npm run build` es el único punto donde los tipos se
verifican de verdad**, junto con lo que tu editor te marque mientras escribes.

La `-b` es de *build mode*, el modo de referencias de proyecto; se explica en §2.

### 1.3 `dependencies` frente a `devDependencies`

La distinción teórica: `dependencies` es lo que necesita el código en ejecución; `devDependencies` es
lo que solo hace falta para desarrollar y compilar.

En una aplicación de servidor (o una librería publicada) la distinción es crítica, porque
`npm install --production` instala solo las primeras. **En una SPA la distinción es casi decorativa**:
lo que acaba en el paquete servido al navegador es lo que se importa desde `src/`, no lo que está
declarado en un campo u otro. Vite hace *tree-shaking* sobre el grafo de importaciones real.

Dicho lo cual, la clasificación sigue siendo documentación para quien lee el fichero, y aquí hay
alguna cosa fuera de sitio:

> **Un hallazgo: tres paquetes están en `dependencies` y deberían estar en `devDependencies`.**
> - **`shadcn` (^4.16.2)** — es una **CLI**. Se ejecuta con `npx shadcn add <componente>`, copia
>   código fuente a `src/components/ui/`, y no se importa jamás desde la aplicación. Es el caso más
>   claro de los tres.
> - **`tailwindcss` y `@tailwindcss/vite`** — Tailwind v4 se procesa en tiempo de compilación y
>   produce CSS; el navegador nunca recibe la librería.
>
> No rompe nada hoy y por eso no lo he tocado. Merece la pena saber por qué está así: la CLI de
> shadcn instala sus paquetes en `dependencies` por defecto.

Y una observación que **sí** confirma el diseño: `react-router`, `@tanstack/react-query`, `zustand`,
`react-hook-form`, `zod` y `gridstack` **no están instalados**. `CLAUDE.md` dice que están «decididos
pero no instalados», y `package.json` lo corrobora. Los dos documentos coinciden con la realidad, que
es exactamente lo que se espera.

### 1.4 Los rangos de versión: `^` frente a `~`

```json
"react": "^19.2.8",        // ^ → cualquier 19.x.y  desde 19.2.8   (permite MINOR)
"typescript": "~6.0.2",    // ~ → cualquier 6.0.x   desde 6.0.2    (solo PARCHE)
```

En versionado semántico `MAYOR.MENOR.PARCHE`:

| Rango | Permite subir | Ejemplo: acepta | Ejemplo: no acepta |
|---|---|---|---|
| `^19.2.8` | menor y parche | `19.3.0`, `19.9.9` | `20.0.0` |
| `~6.0.2` | solo parche | `6.0.3`, `6.0.9` | `6.1.0` |
| `19.2.8` | nada | solo esa | cualquier otra |

**Por qué TypeScript lleva `~` y todo lo demás `^`.** Porque TypeScript **no sigue el versionado
semántico**. Una versión menor suya (`6.0` → `6.1`) puede introducir comprobaciones nuevas o
inferencias más estrictas que hagan fallar código que compilaba. Con `TreatWarningsAsErrors` en el
backend y `strict` en el frontend, eso significa una compilación rota tras un `npm install` que
creías inocuo. El `~` lo evita.

Es una convención tan asentada que la plantilla de Vite ya viene así.

### 1.5 `package-lock.json`

Enorme, ilegible y **hay que versionarlo siempre**.

`package.json` dice `"react": "^19.2.8"`, que es un **rango**. El *lock* dice exactamente qué versión
se instaló, de qué URL, y con qué hash de integridad — y lo hace para el árbol completo de
dependencias transitivas, que son cientos de paquetes.

Sin él, dos `npm install` en dos días distintos pueden producir dos árboles distintos. Con él, el
árbol es idéntico y reproducible.

> **`npm ci` frente a `npm install`**
> - `npm install` **lee y puede modificar** el lock. Si una dependencia nueva cabe en el rango, la
>   actualiza.
> - `npm ci` **obedece el lock al pie de la letra**, borra `node_modules/` y falla si el lock no
>   concuerda con `package.json`.
>
> En tu máquina, `npm install`. En integración continua y en la compilación de despliegue, **`npm ci`
> siempre**: es lo que garantiza que lo que despliegas es lo que probaste.

---

## 2. Los tres `tsconfig`

La pregunta razonable es por qué hacen falta tres ficheros para configurar un compilador.

### 2.1 El problema

`tfgweb/` contiene código que se ejecuta en **dos entornos incompatibles**:

| | `src/**` | `vite.config.ts` |
|---|---|---|
| Se ejecuta en | El navegador | Node.js, en tu máquina |
| Tiene acceso a | `document`, `window`, `fetch` | `process`, `fs`, `path` |
| No debe tocar | `fs`, `process` | `document`, `window` |
| Módulos | Los resuelve el empaquetador | Los resuelve Node |

Un solo `tsconfig` obligaría a incluir los tipos de DOM **y** los de Node a la vez, y entonces
TypeScript te dejaría escribir `fs.readFileSync()` en un componente de React. Compilaría; y
reventaría en el navegador con `fs is not defined`.

### 2.2 La solución: referencias de proyecto

```json
// tsconfig.json — no compila nada; solo reparte
{
  "files": [],
  "references": [
    { "path": "./tsconfig.app.json" },
    { "path": "./tsconfig.node.json" }
  ],
  "compilerOptions": { "baseUrl": ".", "paths": { "@/*": ["./src/*"] } }
}
```

`"files": []` es literal: **este fichero no compila ni un solo archivo**. Es un despachador. Cuando
ejecutas `tsc -b`, TypeScript lee las referencias y compila cada subproyecto con **su** configuración
y **su** conjunto de ficheros.

```text
                    tsconfig.json          ← "files": [], solo reparte
                    ╱            ╲
       tsconfig.app.json      tsconfig.node.json
       include: ["src"]       include: ["vite.config.ts"]
       lib: ES2023 + DOM      lib: ES2023
       types: vite/client     types: node
       jsx: react-jsx         module: nodenext
       module: esnext
```

Cada uno ve exactamente lo que le corresponde. Escribir `document.querySelector` en `vite.config.ts`
es un error de compilación, y escribir `fs.readFileSync` en un componente, también. **La separación
no es organización, es una comprobación.**

### 2.3 `tsconfig.app.json`, opción por opción

```json
"target": "es2023",              // a qué versión de JS se compila
"lib": ["ES2023", "DOM"],        // qué APIs existen: JS moderno + navegador
"module": "esnext",              // deja los import/export tal cual; ya los resuelve Vite
"types": ["vite/client"],        // tipos de import.meta.env — ver §7
```

**Bloque «Bundler mode»** — le dice a TypeScript que no es él quien resuelve los módulos:

```json
"moduleResolution": "bundler",       // resuelve como lo hace Vite, no como Node
"allowImportingTsExtensions": true,  // permite import './x.ts' (Node lo prohibiría)
"verbatimModuleSyntax": true,        // ver abajo
"moduleDetection": "force",          // todo fichero es un módulo, aunque no importe nada
"noEmit": true,                      // ⚡ TypeScript NO GENERA JAVASCRIPT
"jsx": "react-jsx",                  // JSX sin necesidad de importar React
```

**`"noEmit": true` es la clave de todo el montaje.** TypeScript aquí **solo comprueba tipos**; el
JavaScript lo produce Vite. Vuelve a §1.2: ese es el reparto de trabajo que explica el
`tsc -b && vite build`.

**`"verbatimModuleSyntax": true`** merece una nota porque tiene un efecto visible al escribir código.
Obliga a marcar explícitamente las importaciones que son solo de tipos:

```ts
import type { User } from './types';   // ✅ desaparece al compilar
import { User } from './types';        // ❌ error con verbatimModuleSyntax
```

Sin la marca, el empaquetador no puede saber si `./types` tiene efectos secundarios y podría dejar la
importación en el paquete final. Y no es casual que `.oxlintrc.json` tenga
`"typescript/consistent-type-imports": "error"`: **las dos herramientas empujan en la misma
dirección**, una desde el compilador y otra desde el linter.

**Bloque «Linting»** — comprobaciones que no son estrictamente de tipos:

```json
"strict": true,                    // EC-20.10 modo estricto obligatorio
"noUnusedLocals": true,            // EC-20.2 nada sin usar
"noUnusedParameters": true,        // EC-20.2
"erasableSyntaxOnly": true,        // ver abajo
"noFallthroughCasesInSwitch": true // un case sin break es error
```

**`"strict": true`** es un interruptor que enciende ocho comprobaciones a la vez; la que más se nota
es `strictNullChecks`, que hace que `string` y `string | null` sean tipos distintos. Es el equivalente
de `<Nullable>enable</Nullable>` en el backend, y no es coincidencia: **EC-20.10 exige modo estricto
en los dos lados**.

**`"erasableSyntaxOnly": true`** prohíbe las construcciones de TypeScript que generan JavaScript en
vez de desaparecer: `enum`, `namespace`, y los parámetros de constructor con modificador de acceso.
Es lo que garantiza que «borrar los tipos» sea una transformación completa, que es la premisa de la
que depende la velocidad de Vite. El sustituto idiomático de `enum` es
`const Estado = { Activo: 'activo' } as const`.

### 2.4 La repetición de `paths`

`@/*` → `./src/*` aparece **tres veces**: en `tsconfig.json`, en `tsconfig.app.json` y en
`tsconfig.node.json`. Y además, otra vez en `vite.config.ts` como `resolve.alias`.

No es descuido, son dos cosas distintas repetidas por necesidad:

1. **Los `paths` de los tsconfig son solo para TypeScript**, y no se heredan a través de
   `references`: cada subproyecto necesita los suyos. Sirven para que el editor resuelva `@/lib/utils`
   y no lo marque en rojo.
2. **El `alias` de `vite.config.ts` es para el empaquetador**, y es el que de verdad reescribe la ruta
   al construir el paquete.

> **El error típico**
> Cambiar el alias en un sitio y no en el otro. Los síntomas son opuestos y confusos: si solo lo
> cambias en `tsconfig`, el editor está contento y `vite build` falla con *«Failed to resolve
> import»*; si solo lo cambias en `vite.config.ts`, compila y se ejecuta pero el editor lo marca en
> rojo y `tsc -b` falla. **Los dos, siempre.**

---

## 3. `vite.config.ts`

```ts
import { defineConfig } from 'vite';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import babel from '@rolldown/plugin-babel';
import path from 'path';
import tailwindcss from '@tailwindcss/vite';

export default defineConfig({
  plugins: [
    react(),
    babel({ presets: [reactCompilerPreset()] }),
    tailwindcss(),
  ],
  resolve: {
    alias: { '@': path.resolve(__dirname, './src') },
  },
});
```

Lo primero que llama la atención: **la configuración de Vite es TypeScript, no JSON**. Es un módulo
que se ejecuta, así que puede leer variables de entorno, usar condicionales y llamar a funciones.
`defineConfig` no hace nada en tiempo de ejecución: existe únicamente para que el editor sepa el tipo
del objeto y te autocomplete las opciones.

### Los tres plugins

**`react()`** — transforma el JSX y monta la recarga rápida (*fast refresh*): al guardar un
componente, el navegador lo sustituye conservando el estado, sin recargar la página.

**`babel({ presets: [reactCompilerPreset()] })`** — el **React Compiler**, y merece explicación
porque es una decisión de arquitectura del proyecto.

El React Compiler analiza los componentes en tiempo de compilación e inserta la memoización
automáticamente. En la práctica significa que **no hace falta escribir `useMemo`, `useCallback` ni
`React.memo` a mano**: el compilador detecta qué valores pueden reutilizarse entre renderizados y lo
resuelve solo.

Es especialmente pertinente aquí. El editor de planos con Gridstack renderiza muchas celdas y
reacciona a cada arrastre; es justo el escenario donde la memoización manual se vuelve tediosa y
propensa a errores. Y encaja con la decisión ya cerrada de no usar Context para el estado del editor,
sino Zustand: las dos apuntan al mismo problema, evitar re-renderizados innecesarios durante el
arrastre.

**`tailwindcss()`** — Tailwind v4 como plugin de Vite. Diferencia importante frente a v3: **no hay
`tailwind.config.js`**. La configuración vive en el propio CSS, con `@theme` dentro de
`src/index.css`. Por eso `components.json` tiene `"tailwind": { "config": "" }` con la cadena vacía
(§5): no es un olvido, es que ese fichero ya no existe en v4.

### `resolve.alias`

```ts
alias: { '@': path.resolve(__dirname, './src') }
```

Convierte `import { cn } from '@/lib/utils'` en una ruta absoluta real. Es el gemelo del `paths` de
los tsconfig, ya comentado en §2.4: uno para el compilador de tipos, otro para el empaquetador.

`path.resolve` produce una ruta **absoluta**, que es lo que Vite necesita: un alias relativo se
resolvería respecto al fichero que importa, y `@/lib/utils` significaría cosas distintas según desde
dónde se escriba.

---

## 4. `.oxlintrc.json`

### 4.1 Por qué oxlint y no ESLint

Está decidido en `stack_tech.md` y `CLAUDE.md` lo repite: **oxlint, no eslint**. oxlint está escrito
en Rust y es entre uno y dos órdenes de magnitud más rápido, lo que cambia cómo se usa: en vez de
ejecutarse solo antes de un commit, puede correr en cada guardado sin que se note.

(Detalle curioso del repositorio: `.vscode/extensions.json` recomienda tanto `oxc.oxc-vscode` como
`dbaeumer.vscode-eslint`. La segunda es un resto de la plantilla; no hay configuración de ESLint en
el proyecto, así que la extensión no encuentra nada que aplicar.)

### 4.2 Las reglas, agrupadas por la norma que imponen

```json
"no-var": "error",                          // EC-20.12: nunca var en TypeScript
"prefer-const": "error",                    // EC-20.12: const preferente
"no-unused-vars": "error",                  // EC-20.2
"typescript/no-unused-vars": "error",       // EC-20.2, versión con tipos
"typescript/no-explicit-any": "error",      // EC-20.11: prohibido any
"typescript/consistent-type-imports": "error", // pareja de verbatimModuleSyntax (§2.3)
"eqeqeq": "error",                          // === y no ==
"no-empty": ["error", { "allowEmptyCatch": false }],  // EC-50.2
"import/no-cycle": "error",                 // sin dependencias circulares
"react/rules-of-hooks": "error",            // hooks siempre en el nivel superior
"react/exhaustive-deps": "error"            // dependencias completas en useEffect
```

Dos que conviene entender bien:

**`"no-empty": ["error", { "allowEmptyCatch": false }]`** es la traducción mecánica de **EC-50.2**
(«ninguna excepción se captura y se descarta en silencio»). Un `catch {}` vacío es el peor fallo
posible: no falla, no avisa, y hace desaparecer la información de que algo salió mal. Muchas
configuraciones permiten el `catch` vacío por comodidad; aquí se prohíbe a propósito.

**`"eqeqeq": "error"`** obliga a `===`. `==` aplica coerción de tipos con reglas que nadie recuerda
del todo (`'' == 0` es `true`, `null == undefined` es `true`, `'0' == false` es `true`). La regla es
la forma barata de no tener que recordarlas.

### 4.3 La regla que impone la arquitectura

```json
"no-restricted-imports": ["error", {
  "patterns": [{
    "group": ["@/features/*/**"],
    "message": "EC-40.3: un modulo de features/ no importa del interior de otro. ..."
  }]
}]
```

Esta es la más interesante del fichero, porque no es una regla de estilo: **es la regla de
arquitectura EC-40.3 impuesta por una máquina.**

Lee el patrón con cuidado: `@/features/*/**` significa *«dentro de cualquier módulo de features»* —
con **al menos un segmento** después del nombre del módulo. Distingue:

```ts
import { LoginForm } from '@/features/auth/components/LoginForm';  // ❌ interior → error
import { useAuth } from '@/features/auth';                          // ✅ la fachada del módulo
```

Es decir, la regla no prohíbe que dos funcionalidades se comuniquen: prohíbe que una **alcance el
interior** de otra saltándose su punto de entrada. Es la diferencia entre usar una API pública y
meter la mano en las tripas.

Y así se cierra el círculo con `file_structure.md`, que dice que si dos funcionalidades necesitan lo
mismo, ese elemento **asciende** a `components/common/`, `hooks/` o `lib/`. El mensaje de error lo
recuerda literalmente en el momento en que lo necesitas, que es lo que distingue un error útil de uno
que solo molesta.

**Las tres excepciones** de `overrides` son coherentes:

| Excepción | Por qué |
|---|---|
| `src/app/**` | Es la capa de composición: `router.tsx` **tiene** que importar las páginas de cada funcionalidad. Es su trabajo |
| `src/components/ui/**` | Se apaga `react/only-export-components` porque el código de shadcn exporta variantes de CVA junto a los componentes. Es código de terceros que vive en el repo y no se edita a mano |
| `*.config.ts` | No forman parte del árbol de la aplicación |

> **Un patrón que conviene reconocer**
> El proyecto usa exactamente la misma técnica en los dos lados: una regla de arquitectura escrita en
> `CODING_STANDARDS.md` y luego **impuesta mecánicamente** por la herramienta de cada ecosistema —
> `.editorconfig` + `TreatWarningsAsErrors` en el backend, `.oxlintrc.json` en el frontend. Una regla
> que solo vive en un documento se incumple; una que rompe la compilación, no.

---

## 5. `components.json`

Lo lee **únicamente la CLI de shadcn**, cuando ejecutas `npx shadcn@latest add <componente>`. No lo
lee Vite, ni TypeScript, ni el navegador. Si borrases el fichero, la aplicación seguiría funcionando
igual; lo que dejaría de funcionar es añadir componentes nuevos.

```json
{
  "style": "base-nova",
  "rsc": false,
  "tsx": true,
  "tailwind": { "config": "", "css": "src/index.css",
                "baseColor": "neutral", "cssVariables": true },
  "iconLibrary": "lucide",
  "aliases": { "components": "@/components", "ui": "@/components/ui",
               "utils": "@/lib/utils", "lib": "@/lib", "hooks": "@/hooks" }
}
```

| Clave | Qué significa aquí |
|---|---|
| `"style": "base-nova"` | **El campo decisivo.** Las primitivas son **Base UI**, no Radix |
| `"rsc": false` | Sin React Server Components. Coherente con la decisión de SPA sin SSR |
| `"tsx": true` | Genera `.tsx`, no `.jsx` |
| `"tailwind.config": ""` | Vacío **a propósito**: Tailwind v4 no tiene fichero de configuración |
| `"cssVariables": true` | Los colores salen de variables CSS, que es la premisa de **EC-20.13** |
| `"baseColor": "neutral"` | La base es neutra — **EC-20.14** |
| `aliases` | Dónde deposita los ficheros la CLI. Debe concordar con los `paths` de tsconfig |

### El campo que más te va a afectar

`"style": "base-nova"` no es una elección estética: **cambia la librería de primitivas**. Y eso
significa que la mayoría de los ejemplos de shadcn que encuentres escritos —incluidos los de la
documentación oficial y los de cualquier tutorial— están hechos para Radix y **no valen tal cual**:

| | Radix (lo que verás por ahí) | Base UI (lo que usa este proyecto) |
|---|---|---|
| Composición | `asChild` | `render` |
| `Select` | Hijos sueltos | Exige `items` |
| `Accordion`, `ToggleGroup` | `type="multiple"` | `multiple` |

`CLAUDE.md` remite a `.agents/skills/shadcn/rules/base-vs-radix.md` para el detalle. Cuando un ejemplo
copiado no compile, este es el primer sospechoso, y con diferencia.

---

## 6. Los ficheros `.env`

```bash
# tfgweb/.env.example — SE VERSIONA. Plantilla, sin valores reales.
VITE_API_URL=http://localhost:5058/api
VITE_GOOGLE_MAPS_API_KEY=
```

```bash
# tfgweb/.env.local — NO SE VERSIONA. Valores reales.
```

El patrón `.env.example` versionado + `.env.local` ignorado es el equivalente frontend de los
user-secrets del backend, y resuelve el mismo problema: **decir qué variables hacen falta sin
publicar sus valores**. Quien clona el repositorio ve la plantilla, la copia y la rellena.

`.env.local` está cubierto por la raíz del repositorio (`.env.local` y `.env.*.local` en el
`.gitignore` principal) y también por `*.local` en `tfgweb/.gitignore`. Doble red, y bienvenida sea.

Recuerda que `src/config/env.ts` **lanza un error si falta `VITE_API_URL`**: es la misma técnica de
fallo rápido que la guarda de la cadena de conexión en `AddInfrastructure`. Por eso `CLAUDE.md` dice
que hay que copiar `.env.example` a `.env.local` antes del primer `npm run dev`.

### 6.1 Los ficheros que Vite reconoce

| Fichero | Cuándo se carga | ¿Versionar? |
|---|---|---|
| `.env` | Siempre | Sí, si no tiene secretos |
| `.env.local` | Siempre, **salvo en modo test** | **No** |
| `.env.development` | Solo `npm run dev` | Sí |
| `.env.production` | Solo `npm run build` | Sí |
| `.env.development.local` | Solo `dev`, local | **No** |

Los más específicos ganan, y los `.local` ganan a los que no lo son. Es la misma idea de capas que
`appsettings.json` en el backend (`06-configuracion-backend.md` §6): una base versionada, y encima
una capa local que la pisa y no sale del repositorio.

### 6.2 El prefijo `VITE_` y por qué existe

**Vite solo expone al código de la aplicación las variables que empiezan por `VITE_`.** El resto
existen durante la compilación pero son inalcanzables desde `src/`.

No es un capricho de nomenclatura: es una **medida de seguridad**. Sin ese filtro, un `import.meta.env`
descuidado podría filtrar cualquier variable de entorno de la máquina que compila —incluida la cadena
de conexión a PostgreSQL si compilas en el mismo servidor— al paquete que se descarga en el navegador.
El prefijo obliga a que exponer algo sea un acto deliberado y visible en el nombre.

Nota de tipado: `"types": ["vite/client"]` en `tsconfig.app.json` es lo que hace que
`import.meta.env` exista para TypeScript. Para que tus `VITE_*` estén tipadas y no salgan como
`string | undefined`, se declara una interfaz `ImportMetaEnv` en un `env.d.ts`.

---

## 7. Lo que va al navegador es público. Sin excepciones.

Esta sección es corta y es la más importante del documento.

`import.meta.env.VITE_GOOGLE_MAPS_API_KEY` **no es una consulta en tiempo de ejecución**. Vite hace
una **sustitución textual** durante la compilación:

```ts
// Lo que escribes
const clave = import.meta.env.VITE_GOOGLE_MAPS_API_KEY;

// Lo que hay en dist/assets/index-a1b2c3.js
const clave = "AIzaSyD-TU_CLAVE_LITERALMENTE_AQUI";
```

Está en el JavaScript que cualquiera puede descargar y abrir con un editor de texto. El propio
`.env.example` lo avisa:

> *«todo lo expuesto con el prefijo `VITE_` se incrusta en el paquete servido al navegador y es
> público. La clave de Google Maps debe restringirse por dominio desde la consola de Google Cloud»*

De ahí se deducen dos reglas que no admiten matices:

1. **Ninguna credencial que deba permanecer secreta puede vivir en un `VITE_`.** No hay forma de
   esconderla: ofuscarla no sirve, y cargarla desde el servidor tampoco si el navegador acaba
   usándola. Si un secreto tiene que ser secreto, la operación que lo usa va **en el backend**.
2. **Lo que sí puede ir es lo que se protege por otro medio.** La clave de Google Maps es pública por
   diseño; lo que impide que un tercero la gaste no es el secreto, es la **restricción por dominio**
   configurada en Google Cloud. Es una diferencia conceptual que conviene tener clara: hay claves
   que identifican, y hay claves que autorizan. Solo las segundas necesitan ser secretas.

Y el corolario para este proyecto: la clave de la API de IA que sugiere recetas **jamás** puede ser
un `VITE_`. Esa llamada la hace el backend, con `Ai:ApiKey` leído de los user-secrets o de una
variable de entorno del servidor. `03-Program.futuro.cs` la registra ahí precisamente por esto.

---

## 8. Autocomprobación

**1. `npm run dev` arranca sin quejarse, pero `npm run build` falla con errores de tipo. ¿Cómo puede
ser, si es el mismo código?**

<details><summary>Respuesta</summary>

Porque **Vite no comprueba tipos**. Se limita a borrar las anotaciones y empaquetar, que es lo que lo
hace rápido; `npm run dev` arranca alegremente con el código mal tipado.

`npm run build` es `tsc -b && vite build`, y ese primer comando **sí** comprueba. Es el único punto
del flujo donde los tipos se verifican de verdad, junto con lo que tu editor te marque mientras
escribes.

Es exactamente lo contrario del backend, donde `dotnet build` no distingue entre «comprobar» y
«generar»: son el mismo paso. En el frontend son dos herramientas separadas y solo una de ellas mira
los tipos.
</details>

**2. Añades `import { LayoutCard } from '@/features/layouts/components/LayoutCard'` dentro de
`src/features/shoppingLists/pages/ListPage.tsx`. `npm run lint` falla. ¿Por qué, y cuáles son las
salidas correctas?**

<details><summary>Respuesta</summary>

Por `no-restricted-imports` con el patrón `@/features/*/**`, que impone **EC-40.3**: un módulo de
`features/` no importa del interior de otro. El módulo `shoppingLists` está metiendo la mano en las
tripas de `layouts` en vez de usar su punto de entrada.

Tres salidas, en orden de preferencia:

1. **Ascender el componente.** Si `LayoutCard` lo necesitan dos funcionalidades, ya no pertenece a
   ninguna: va a `src/components/common/`.
2. **Exportarlo desde la fachada** de `layouts` (`src/features/layouts/index.ts`) e importar
   `from '@/features/layouts'`, que la regla sí permite.
3. **Replantear el diseño.** Que una lista de la compra necesite pintar la tarjeta de un plano puede
   ser señal de que el límite entre las dos funcionalidades está mal trazado.

Lo que **no** es una salida es añadir el fichero a `overrides`. Las tres excepciones que hay
(`src/app/**`, `src/components/ui/**`, `*.config.ts`) están justificadas por su papel; añadir la
cuarta por comodidad convierte la regla en decoración.
</details>

**3. `tailwind.config` está vacío en `components.json`. ¿Es un error de configuración?**

<details><summary>Respuesta</summary>

No. **Tailwind v4 no tiene fichero de configuración JavaScript.** Lo que en v3 era
`tailwind.config.js` ahora se declara en el propio CSS, con la directiva `@theme` dentro de
`src/index.css`.

Por eso la cadena está vacía y por eso `"css": "src/index.css"` sí apunta a algo: ese fichero es
ahora la configuración *y* la hoja de estilos. Es también donde viven los tokens semánticos que
exige **EC-20.13** (`bg-primary`, `text-muted-foreground`, `border-border`).

Consecuencia práctica: cualquier tutorial que te diga «edita tu `tailwind.config.js` y añade...»
está escrito para v3 y hay que traducirlo.
</details>

**4. Necesitas la clave de la API de IA para sugerir recetas desde el frontend. ¿La pones como
`VITE_AI_API_KEY` en `.env.local`?**

<details><summary>Respuesta</summary>

**No, en ningún caso.** Vite sustituye textualmente los `import.meta.env.VITE_*` durante la
compilación, así que la clave acabaría escrita en claro en un `.js` de `dist/` que cualquiera puede
descargar y abrir. Ofuscarla no sirve de nada.

La llamada al modelo se hace **desde el backend**: `Application` declara `IRecipeSuggester`,
`Infrastructure` lo implementa con un `HttpClient`, y la clave se lee de `Ai:ApiKey` — user-secrets
en desarrollo, variable de entorno en el servidor. El frontend llama a tu propia API, que ya está
autenticada con JWT, y nunca ve la clave.

El contraste con Google Maps aclara el criterio: `VITE_GOOGLE_MAPS_API_KEY` **sí** puede ir en el
frontend, pero no porque sea menos importante, sino porque **lo que la protege no es el secreto**,
sino la restricción por dominio configurada en Google Cloud. Es una clave que identifica el origen,
no una que autoriza el gasto sin más comprobación.
</details>

**5. ¿Por qué `typescript` lleva `~6.0.2` y todo lo demás `^`?**

<details><summary>Respuesta</summary>

Porque **TypeScript no sigue el versionado semántico**. Una versión menor suya (`6.0` → `6.1`) puede
añadir comprobaciones o afinar la inferencia de forma que código que compilaba deje de compilar. Para
TypeScript, una versión menor es lo que para otros sería una mayor.

`~` limita las actualizaciones a parches (`6.0.x`), así que un `npm install` rutinario no puede
romperte la compilación. Con `^` bastaría un `npm install` un martes cualquiera para que
`npm run build` empezase a fallar sin haber tocado una línea de código.

Es una convención tan asentada que la plantilla oficial de Vite ya viene con ese rango.
</details>

---

**Siguiente:** `08-configuracion-transversal.md` — `.editorconfig`, los `.gitignore`, `.vscode/`,
`.claude/` y `skills-lock.json`.
