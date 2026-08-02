# Decisiones de diseño técnico

Este documento recoge las decisiones sobre tecnologías y frameworks del proyecto. Para cada
decisión cerrada se indica la opción elegida, su justificación y las alternativas descartadas con
el motivo del descarte.

## Frontend

Frontend desarrollado principalmente con TypeScript y REACT. Se insta a un desarrollo simple pero
efectivo para la aplicación que tiene un tamaño pequeño.

### Arquitectura de frontend

**Decisión: Single Page Application (SPA) con renderizado en cliente, organizada internamente como
monolito modular por features.**

Conviene precisar que las opciones valoradas no son todas comparables entre sí: SPA, SSR y RSC son
estrategias de renderizado, mientras que el *modular frontend monolith* es una forma de organizar
el código fuente. No son excluyentes, de modo que la decisión adopta ambas: SPA como estrategia de
renderizado y monolito modular como organización interna.

Justificación:

1. **Ausencia de requisitos de SEO.** Según las funcionalidades definidas en
   [diseño-tfg.md](./diseño-tfg.md#funcionalidades-usuario), la única funcionalidad disponible para
   un usuario no registrado es registrarse. La totalidad del contenido queda tras la autenticación
   por JWT, por lo que el beneficio principal del renderizado en servidor —la indexación por
   buscadores y el primer pintado de contenido público— no resulta aplicable.
2. **Homogeneidad de la infraestructura de despliegue.** SSR y RSC requieren un runtime de Node.js
   en producción, que convivería con el servidor ASP.NET Core del backend. Se evita así mantener,
   configurar y desplegar dos servidores de aplicación distintos.
3. **Naturaleza cliente de las funcionalidades centrales.** El editor de planos, construido sobre
   Gridstack.js, se basa en manipulación directa del DOM con arrastrar y soltar. El mapa embebido
   de Google Maps opera igualmente en cliente. Ninguna de las dos se beneficia del renderizado en
   servidor.
4. **Coherencia con el resto del stack.** Vite es una herramienta de construcción orientada a SPA, y
   el modelo de despliegue previsto en [file_structure.md](./file_structure.md) ya asume esta
   arquitectura al copiar el directorio `dist/` generado por Vite al directorio `wwwroot` del
   backend. Esto produce un único artefacto desplegable que sirve tanto los recursos estáticos como
   la API.

Contrapartida asumida: el mayor tamaño del paquete inicial de JavaScript, característico de las
SPA. Se mitiga mediante división de código por rutas (`React.lazy` junto a `Suspense`), de forma
que el editor de planos y la propia librería Gridstack se descarguen únicamente al acceder a esa
pantalla.

Alternativas descartadas:

- **SSR**: complejidad de infraestructura sin beneficio medible en este contexto.
- **RSC**: mismo motivo que SSR, con el añadido de que su soporte en Vite sigue siendo experimental
  y su adopción en producción implicaría migrar a Next.js.

### Framework e interacciones

React.

### Framework visual

**Decisión: Tailwind CSS v4 junto a shadcn/ui.**

Justificación:

1. **Accesibilidad.** shadcn/ui se construye sobre las primitivas de Radix UI, que implementan
   captura de foco, navegación por teclado y atributos ARIA correctos en componentes complejos como
   diálogos, menús y selectores. Cubre el requisito de accesibilidad sin necesidad de implementarlo
   desde cero.
2. **Propiedad del código de los componentes.** shadcn/ui no es una dependencia opaca: sus
   componentes se copian al propio repositorio (`src/components/ui/`). Esto permite comprender y
   modificar cada componente sin depender de la API de personalización de una librería externa.
3. **Compatibilidad con Gridstack.** Gridstack genera y posiciona su propio DOM mediante CSS
   propio. La aplicación de clases de utilidad sobre esos nodos —por ejemplo, para diferenciar
   visualmente los tipos de sección: entrada, pasillo, zona de producto, etc.— resulta directa, y no
   existe una capa de CSS-in-JS en tiempo de ejecución que pueda interferir con el posicionamiento
   absoluto de la cuadrícula.
4. **Diseño responsive.** El enfoque *mobile-first* mediante prefijos de breakpoint (`sm:`, `md:`,
   `lg:`) se ajusta al requisito de adaptabilidad a dispositivos móviles.
5. **Tamaño del CSS resultante.** Solo se incluyen en el paquete final las utilidades efectivamente
   empleadas. Además, la versión 4 se integra mediante un complemento de Vite, sin configuración
   adicional de PostCSS.

Alternativas descartadas:

- **Material UI**: proporciona un catálogo de componentes más completo de partida (DataGrid,
  Snackbar, Dialog), lo que supondría una implementación inicial más rápida. Se descarta por su
  mayor tamaño de paquete, una estética Material muy marcada y una personalización más rígida.
- **Ant Design**: orientado a aplicaciones de escritorio con alta densidad de información, con peor
  ajuste al requisito de diseño responsive del proyecto.
- **DaisyUI**: aporta únicamente clases CSS sobre Tailwind, sin primitivas accesibles para
  componentes interactivos como modales o desplegables.
- **Headless UI**: menor catálogo de componentes que Radix UI y menor actividad de mantenimiento.

### Gestor de paquetes

NPM.

### Build tool

Vite.

### Router

React Router, empleado en modo declarativo (biblioteca de enrutado), no en modo framework, en
coherencia con la decisión de arquitectura SPA.

### Gestión de peticiones

TanStack Query (React Query).

### Gestión de estado

**Decisión: Zustand para el estado de cliente, delegando el estado de servidor en TanStack Query.**

El punto de partida del análisis es que, al haberse adoptado TanStack Query, la mayor parte del
estado de la aplicación deja de ser un problema de gestión de estado global. Los planos, las listas
de la compra, los precios y los puntos de venta constituyen estado de servidor, cuya caché,
revalidación y sincronización quedan a cargo de Query. El estado global de cliente restante se
reduce a tres ámbitos:

| Store | Contenido |
| ----- | --------- |
| `useAuthStore` | token JWT y datos del usuario autenticado (middleware `persist`) |
| `useEditorStore` | plano en edición, herramienta seleccionada, celda activa |
| `useUiStore` | tema, barra lateral, modales |

Justificación:

1. **Tamaño y simplicidad.** Aproximadamente 1 KB, sin necesidad de envolver la aplicación en un
   `Provider` y con una API basada directamente en hooks.
2. **Suscripción por selector.** Un componente solo se vuelve a renderizar cuando cambia la porción
   concreta del estado que consume. Resulta especialmente relevante en el editor de planos, donde
   el estado se modifica de forma continua durante el arrastre de elementos.
3. **Extensibilidad mediante middlewares.** `persist` para conservar la sesión, `devtools` para
   inspección, y `zundo` en caso de que el editor requiera deshacer y rehacer, sin necesidad de
   reescribir el store.

Alternativa descartada:

- **Redux Toolkit**: su ventaja principal reside en las herramientas de depuración con
  *time-travel* y en una disciplina estricta de mutaciones, de valor en equipos amplios con estado
  compartido complejo. En este proyecto, con el estado de servidor ya cubierto por TanStack Query,
  implicaría mantener una capa de slices, actions y reducers para tres ámbitos de estado reducidos.

### Validación de formularios

**Decisión: react-hook-form junto a Zod.**

Permite replicar en cliente las validaciones definidas en las reglas de negocio
[RN-10](./logica-de-negocio.md#rn-10-validaciones-de-datos-de-usuario) y
[RN-20.1](./logica-de-negocio.md#201-validación-de-integridad-de-correo-y-contraseña), y reutilizar
los esquemas de Zod como tipos de TypeScript de los DTOs, evitando duplicar la definición de los
tipos. La validación en cliente no sustituye a la validación en servidor, que sigue siendo la
autoritativa.

### Optimización de renderizado

Se habilita el React Compiler (`babel-plugin-react-compiler`), ya configurado en `vite.config.ts`,
que aplica memoización de forma automática y reduce la necesidad de optimización manual de
re-renderizados.

## Backend

Backend desarrollado en C#, .NET y PostgreSQL.

### Arquitectura para backend

Pendiente de decisión.

### Object Relational Mapper

Entity Framework, tooling con LINQ. A no ser que haya algo mejor.

### Postgres Driver

npgsql.entityframeworkcore.postgresql

### Gestión de paquetes

NuGet

### Documentación de API

Swagger

## Frameworks externos (librerías)

Interfaz de creación y edición de planos, librería JavaScript: [Gridstack.js](https://gridstackjs.com/)
Web Scraping en backend .Net: [AngleSharp](https://anglesharp.github.io/)
