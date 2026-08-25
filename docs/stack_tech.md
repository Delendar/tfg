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

1. **Accesibilidad.** shadcn/ui se construye sobre primitivas sin estilo que implementan captura de
   foco, navegación por teclado y atributos ARIA correctos en componentes complejos como diálogos,
   menús y selectores. Cubre el requisito de accesibilidad sin necesidad de implementarlo desde
   cero. La capa de primitivas empleada es **Base UI** (`@base-ui/react`), no Radix UI: es la que
   la CLI de shadcn instala por defecto en los proyectos nuevos —el estilo registrado en
   `components.json` es `base-nova`— y por tanto la que corresponde a un proyecto iniciado en 2026.
   La diferencia con Radix es de API, no de accesibilidad: Base UI compone mediante la propiedad
   `render` donde Radix empleaba `asChild`, y cambia la firma de varios componentes (`Select` exige
   la propiedad `items`, `Accordion` y `ToggleGroup` usan `multiple` en lugar de `type`, `Slider`
   acepta un número escalar). Las diferencias completas están recogidas en
   `.agents/skills/shadcn/rules/base-vs-radix.md`.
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
- **Headless UI**: menor catálogo de componentes que Base UI y menor actividad de mantenimiento.
- **Radix UI como capa de primitivas**: es la base histórica de shadcn/ui, y a ella responden
  todavía la mayoría de los ejemplos de terceros. Se descarta porque la CLI ya no la instala por
  defecto en proyectos nuevos y porque mezclar ambas obligaría a mantener dos convenciones de
  composición distintas (`asChild` y `render`) dentro del mismo repositorio.

### Paleta de color

**Decisión: la paleta de partida de la interfaz es «Glowing Horizon»**
(`utiles/glowing_horizon_palette.jpg`), con el naranja pastel `#FFB343` como color principal y
`#42EAFF`, `#4272FF` y `#FF7E42` como complementarios.

Justificación:

1. **Un tema, no colores sueltos.** Los cuatro colores no se escriben en los componentes: alimentan
   los tokens semánticos de `tfgweb/src/index.css` (`--primary`, `--accent`, `--chart-*`), que es
   lo que shadcn/ui consume. Así el modo claro y el oscuro derivan de la misma definición y la CLI
   puede regenerar un componente sin que pierda el aspecto.
2. **Contraste entre las dos familias.** El eje cian-azul y el eje ámbar-naranja son casi
   complementarios, lo que da un color de acento que se distingue del principal sin recurrir a un
   tercer tono ajeno a la paleta. Es útil en el editor de planos, donde cada tipo de sección
   —entrada, pasillo, zona de producto, zona de cobro— necesita ser distinguible de un vistazo.
3. **La transición es acotada.** La rampa `--chart-1..5` ya recorre las familias ámbar y naranja;
   lo que queda por reasignar es `--primary`, que hoy conserva el cian-azul que dejó la CLI de
   shadcn en lugar del naranja principal de la paleta.

**La paleta es de acento, no de superficie.** Los fondos y el texto corriente se quedan en los
neutros por defecto de shadcn —blanco con texto casi negro, gris muy oscuro con texto casi blanco—,
y los cuatro colores se reservan para bordes, botones, símbolos y textos que actúan como enlace. El
motivo es medible: los tres primeros rondan entre 1.8:1 y 2.5:1 de contraste sobre blanco, de modo
que como texto pequeño incumplirían el requisito de accesibilidad que justifica el punto 1 de la
sección anterior. Como relleno con texto oscuro encima rinden 8.6:1, y sobre el gris del modo
oscuro, entre 6:1 y 10.5:1.

Las reglas de código que se derivan de esta decisión —prohibición de colores literales en el
marcado, y el reparto por uso con sus variantes de claridad— son
[EC-20.13](/docs/CODING_STANDARDS.md#ec-2013-los-colores-salen-de-los-tokens-del-tema-nunca-del-marcado)
y [EC-20.14](/docs/CODING_STANDARDS.md#ec-2014-la-base-es-neutra-la-paleta-es-para-los-detalles).

La regla de código que se deriva de esta decisión —prohibición de colores literales en el marcado,
con la conversión a OKLCH de los cuatro tonos— es
[EC-20.13](/docs/CODING_STANDARDS.md#ec-2013-los-colores-salen-de-los-tokens-del-tema-nunca-del-marcado).

### Gestor de paquetes

NPM.

### Build tool

Vite.

### Router

React Router empleado **como biblioteca, no como framework**, en coherencia con la decisión de
arquitectura SPA: se descarta su modo framework, que introduce su propio proceso de construcción y
renderizado en servidor.

De los dos modos disponibles como biblioteca se adopta el **modo data** (`createBrowserRouter`
junto a `RouterProvider`), frente al modo declarativo (`<BrowserRouter>` con `<Routes>`), por
permitir definir un `errorElement` por ruta y por su mejor integración con los layouts anidados y la
carga diferida de componentes. Los *loaders* y *actions* que ofrece este modo no se emplean, dado
que la obtención de datos corresponde a TanStack Query.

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

**Decisión: Clean Architecture en su variante pragmática, distribuida en cuatro proyectos.**

```
src/
├── Tfg.Domain/          # Entidades, enums y reglas de negocio (RN). Sin dependencias externas.
├── Tfg.Application/     # Casos de uso (CU), interfaces de puertos, DTOs y validadores.
├── Tfg.Infrastructure/  # EF Core y Npgsql, AngleSharp, Google Maps, IA, JWT, correo.
└── Tfg.Api/             # Controladores, inyección de dependencias, middleware y OpenAPI.
tests/
├── Tfg.Domain.Tests/
├── Tfg.Application.Tests/
└── Tfg.Api.IntegrationTests/
```

Regla de dependencias: `Domain` no referencia ningún otro proyecto; `Application` referencia
únicamente a `Domain`; `Infrastructure` referencia a `Application` e implementa las interfaces que
esta declara; `Api` referencia a `Infrastructure` exclusivamente para el registro de dependencias
en el arranque (*composition root*), mientras que el código de sus controladores solo interactúa
con `Application`.

Esta estructura constituye una evolución de la esbozada en
[file_structure.md](./file_structure.md): el proyecto `Core` se divide en `Domain` y `Application`,
y `Data` pasa a denominarse `Infrastructure`, dado que en él no reside únicamente el acceso a datos
sino también el resto de integraciones externas.

Justificación:

1. **Correspondencia con la especificación existente.** La capa `Application` se organiza por casos
   de uso y la capa `Domain` alberga las reglas de negocio, lo que produce una correspondencia
   prácticamente unívoca con los identificadores `CU-NN` de
   [especificacion-funcional.md](./especificacion-funcional.md) y `RN-NN` de
   [logica-de-negocio.md](./logica-de-negocio.md). Esto permite mantener la trazabilidad entre la
   especificación y la implementación:

   ```
   CU-01 Registrar usuario   →  Application/Users/RegisterUser/RegisterUserHandler.cs
   RN-10.1, RN-10.2, RN-10.3 →  Domain/Users/UserRules.cs + validador en Application
   ```

2. **Aislamiento de las integraciones externas.** El sistema depende de cuatro servicios externos:
   la API de Google Maps, los catálogos web de los puntos de venta compatibles, el modelo de
   inteligencia artificial para la sugerencia de recetas y el servicio de correo electrónico para
   la verificación de cuentas. La inversión de dependencias permite que `Application` declare los
   puertos (`IPriceScraper`, `IPlaceLookup`, `IRecipeSuggester`) y que `Infrastructure` aporte sus
   implementaciones, de modo que la lógica de negocio pueda probarse sin acceso a la red y que un
   cambio en el HTML de un catálogo afecte a una única clase de infraestructura.
3. **Testabilidad de los componentes algorítmicos.** La conversión de un plano a grafo, la
   optimización de rutas y el sistema recomendador por co-ocurrencia constituyen lógica pura, sin
   dependencia del mecanismo de persistencia. Situarlos en `Domain` y `Application` permite
   verificarlos mediante pruebas unitarias sin necesidad de una instancia de PostgreSQL.
4. **Verificación de la arquitectura en tiempo de compilación.** La separación en cuatro proyectos,
   frente a la separación en carpetas de un único proyecto, hace que el compilador impida
   introducir dependencias que violen la regla enunciada: al no referenciar `Domain` a EF Core,
   resulta imposible acoplar el dominio al mecanismo de persistencia de forma inadvertida.

Decisiones pragmáticas adoptadas para evitar la ceremonia habitualmente asociada a esta
arquitectura:

- **No se emplea un patrón repositorio genérico.** `DbSet<T>` constituye ya una implementación del
  patrón repositorio y `DbContext` una implementación de unidad de trabajo, por lo que envolverlos
  en un `IRepository<T>` añade una capa que además limita el uso de LINQ y de carga relacionada.
  En su lugar, `Application` declara una interfaz `IAppDbContext` que expone los `DbSet` y
  `SaveChangesAsync`, implementada por el `AppDbContext` de `Infrastructure`. Se definirán
  repositorios específicos únicamente donde exista complejidad real de consulta, como en las
  consultas de co-ocurrencia del sistema recomendador.
- **No se emplea MediatR.** El desacoplamiento entre controlador y caso de uso que proporciona no
  resulta necesario a esta escala, e introduce un nivel de indirección que dificulta el seguimiento
  del flujo de ejecución. Los manejadores de caso de uso se inyectan directamente en los
  controladores.
- **Modelado de dominio rico aplicado de forma selectiva.** No se adopta el conjunto de patrones
  tácticos de DDD de forma generalizada. Sí se aplica al plano de distribución, por ser el único
  concepto con invariantes suficientemente ricas —ya especificadas en
  [diseño-tfg.md](./diseño-tfg.md#planos-validacion)—, que se modela como un objeto de dominio
  responsable de su propia validación en lugar de como una cadena JSON validada en el controlador.

Alternativas descartadas:

- **Arquitectura en N capas clásica** (controlador, servicio, repositorio): más sencilla de
  comprender, pero sus dependencias apuntan hacia la infraestructura, de modo que la lógica de
  negocio queda acoplada a EF Core y su verificación exige una base de datos.
- **Vertical Slice Architecture**: adecuada para APIs extensas desarrolladas por equipos, en las
  que cada funcionalidad evoluciona de forma independiente. Se descarta porque el sistema
  recomendador, el enrutado y la validación de planos se emplean desde varias funcionalidades, lo
  que induciría duplicación o la aparición de un módulo compartido que reintroduce las capas.
- **Microservicios**: desproporcionado para un proyecto desarrollado por una sola persona y con un
  único destino de despliegue.

### Exposición de la API

**Decisión: controladores (`ApiController`), en lugar de Minimal APIs.**

Se sustituye así el enfoque del andamiaje inicial generado por la plantilla de .NET. Justificación:
la agrupación por recurso se ajusta al volumen de endpoints previsto, las convenciones del atributo
`[ApiController]` aportan comportamientos útiles de forma automática —como la respuesta 400 ante un
modelo inválido— y la documentación disponible es más abundante. Las Minimal APIs resultan
ventajosas en APIs reducidas o con requisitos de rendimiento estrictos; con el número de endpoints
estimado obligarían a definir convenciones propias de agrupación.

Los errores se devuelven conforme a `ProblemDetails` (RFC 7807) mediante un middleware de manejo de
excepciones, que traduce los códigos de error definidos en las reglas de negocio
(`ERROR_EMAIL_ALREADY_EXISTS`, `ERROR_EMAIL_INVALID`, etc.) a los códigos de estado HTTP
correspondientes.

### Autenticación y gestión de sesión

**Decisión: token de acceso JWT de vida corta acompañado de un token de refresco persistido y
revocable.**

Un JWT es autocontenido y se valida mediante su firma, sin consultar ningún almacén, por lo que no
puede invalidarse antes de su expiración. Esto entra en conflicto con las post-condiciones
especificadas para el cierre de sesión y para la eliminación de cuenta, que exigen la invalidación
del token.

El esquema adoptado resuelve dicho conflicto: el token de acceso mantiene una vigencia breve
(aproximadamente 15 minutos) y se valida sin estado, mientras que el token de refresco se almacena
en base de datos y puede revocarse. El cierre de sesión y la eliminación de cuenta revocan el token
de refresco, de modo que la sesión no puede prolongarse más allá de la vigencia restante del token
de acceso. Requiere una tabla adicional para los tokens de refresco y un endpoint de renovación.

Alternativas descartadas:

- **Lista de revocación**: más simple, pero exige consultar el almacén de tokens revocados en cada
  petición, lo que anula la principal ventaja de un token autocontenido.
- **Relajar el requisito** (expiración por tiempo únicamente): sin coste de implementación, pero
  obliga a reescribir las post-condiciones de los casos de uso afectados y degrada la seguridad
  ante el robo de un token.

#### Gestión de JWT en backend

Se hará uso de la librería `Microsoft.AspNetCore.Authentication.JwtBearer` para la gestión y autenticación por medio de JWT y la librería `System.IdentityModel.Tokens.Jwt` para el refresco de tokens.

#### Transporte del token de refresco

**Decisión: el token de refresco viaja en una cookie `HttpOnly`; el token de acceso viaja en el
cuerpo de la respuesta y reside solo en memoria del cliente.**

El token de acceso tiene que ser legible por JavaScript porque el cliente lo escribe en la cabecera
`Authorization: Bearer`. El de refresco no: solo lo consume el *endpoint* de renovación, así que
puede entregarse en una cookie que el navegador adjunte por sí mismo y que ningún script pueda
leer. Como es el secreto de vida larga —hasta treinta días de vigencia de familia frente a los
quince minutos del de acceso—, es el que merece esa protección.

La cookie se emite con los atributos `HttpOnly`, `Secure`, `SameSite=Strict` y
`Path=/api/auth/refresh`, de modo que no se envía en ninguna petición que no sea la de renovación,
y con un `Max-Age` igual a la vigencia del token que transporta.

Lo que esto protege y lo que no: `HttpOnly` impide la **exfiltración** del secreto, no su uso. Un
script inyectado en la página sigue pudiendo invocar el *endpoint* de renovación desde el mismo
origen y obtener un token de acceso, porque el navegador adjunta la cookie igual. Lo que ya no
puede es llevarse el secreto fuera del navegador para usarlo más tarde o desde otra máquina, que es
la diferencia entre una sesión comprometida mientras la página está abierta y una credencial de
treinta días en manos de un tercero.

CSRF: el `SameSite=Strict` basta. La renovación la dispara siempre una petición del propio SPA ya
cargado, que es del mismo sitio; una petición forjada desde otro origen no llevaría la cookie, y
aunque la llevase no podría leer la respuesta —el token de acceso va en el cuerpo—, con lo que el
único efecto sería una rotación silenciosa.

Consecuencias que hay que respetar al implementar:

- En despliegue, `dist/` se sirve desde el `wwwroot` del backend, así que el SPA y la API comparten
  origen y la cookie funciona sin más. En desarrollo no: hoy `VITE_API_URL` apunta a
  `http://localhost:5058/api` mientras Vite sirve en otro puerto, lo que es origen cruzado y
  obligaría a `SameSite=None` y a CORS con credenciales. Se resuelve con un *proxy* de Vite hacia
  el backend y una `VITE_API_URL` relativa (`/api`), de forma que los atributos de la cookie sean
  idénticos en desarrollo y en producción.
- `useAuthStore` **no** persiste ningún token. Con `persist` solo sobrevive el perfil del usuario;
  la sesión se recupera al arrancar llamando a la renovación, que triunfa si la cookie sigue viva.
- Un cliente nativo o móvil no puede usar este transporte. No hay ninguno previsto; si lo hubiera,
  necesitaría la variante del cuerpo, y el modelo de datos la admite sin cambios.

Alternativa descartada:

- **Token de refresco en el cuerpo de la respuesta**, almacenado por el cliente. Es más simple, no
  tiene superficie de CSRF, funciona entre orígenes distintos sin configuración y serviría a un
  cliente móvil. Se descarta porque obliga a guardar el secreto de vida larga en algún sitio que
  JavaScript pueda leer, y entonces cualquier script inyectado se lo lleva.

### Persistencia

Migraciones gestionadas con EF Core mediante enfoque *code-first*, residentes en
`Tfg.Infrastructure`. Las entidades se definen como POCOs en `Tfg.Domain` y su configuración se
realiza mediante la API fluida en `Tfg.Infrastructure`, con el fin de que el dominio no dependa de
EF Core.

Para respetar las convenciones de nomenclatura de PostgreSQL establecidas en
[arquitectura-de-datos.md](./arquitectura-de-datos.md) se emplea el paquete
`EFCore.NamingConventions`, que traduce automáticamente los identificadores en `PascalCase` de las
entidades de C# a `snake_case` en la base de datos, evitando anotar cada propiedad manualmente.

### Procesos en segundo plano

**Decisión: `BackgroundService` con `PeriodicTimer`, alojado en el proceso de la API.**

El escaneo de precios no responde a una petición HTTP, sino a una ejecución programada. Un servicio
alojado nativo de ASP.NET Core resulta suficiente para ejecuciones periódicas y no introduce
dependencias adicionales. La orquestación reside en `Application` y el análisis del HTML mediante
AngleSharp en `Infrastructure`.

Consideración de implementación: un `BackgroundService` se registra con ámbito *singleton*,
mientras que `DbContext` se registra con ámbito *scoped*, por lo que resulta necesario crear un
ámbito por ejecución mediante `IServiceScopeFactory` en lugar de inyectar el contexto directamente.

Si en el futuro se requiriesen reintentos, historial de ejecuciones o un panel de control, podría
sustituirse por Hangfire sin alterar la lógica de scraping.

### Catálogo normalizado de productos y escaneo de precios

**Decisión: catálogo en dos niveles —concepto y término del catálogo—, con las variantes
representadas como atributos en `JSONB`, en lugar de un árbol de ítems o un modelo EAV.**

Un producto con dos atributos (p. ej. «desnatada» y «sin lactosa») se encuentra por cualquiera de
los dos sin que el catálogo tenga que crecer combinatoriamente por cada combinación posible.

Alternativas descartadas:

- **Árbol de ítems** (`catalog_items.parent_id`, con «Leche sin lactosa» colgando de «Leche»):
  conceptualmente el más simple, pero un nodo del árbol es un cubo y un SKU solo cabe en uno; un
  producto con dos atributos («Leche Kaiku sin lactosa desnatada») tendría que archivarse bajo uno
  de los dos y quien buscase el otro no lo encontraría nunca. Cubrir el caso exige un nodo por
  combinación.
- **EAV** (`attributes` + `attribute_values` + `product_attribute`), el modelo de Magento y
  PrestaShop: máxima flexibilidad, pero filtrar por dos atributos son dos *self-joins* y no hay
  tipado; `JSONB` con índice GIN resuelve lo mismo con una tabla y una consulta.
- **Columnas por categoría** (una tabla `milk_products`, otra `yogurt_products`): no escala en un
  catálogo abierto.
- **Híbrido árbol + atributos**: permitiría además navegar el catálogo por jerarquía, pero se
  descarta por plazo —son dos modelos pagados para usar uno y medio.

Otras decisiones del mismo diseño, con su motivo:

- **Los atributos restrictivos** (`lactosa`, `gluten`) **son un filtro duro que el escaneo de
  precios nunca relaja**: ofrecer leche normal a quien pidió sin lactosa es un resultado
  incorrecto, no uno peor. Los relajables (`grasa`, `tratamiento`) sí se pueden incumplir a cambio
  de una oferta más barata.
- **El catálogo se origina en una semilla curada a mano**, redactada a partir de un primer scrape
  real, y no en agrupación automática de los nombres crudos: da realismo al corpus sin el riesgo de
  que la agrupación no converja.
- **No se modela identidad de producto entre sitios**: ninguna funcionalidad la necesita y es la
  parte cara del proyecto.
- **El histórico de precios (`prices`) es *append-only* y solo inserta cuando el precio cambia**
  respecto al último conocido, en vez de una copia periódica del catálogo entero.
- **El precio vigente se desnormaliza en `site_products`**, para que el camino de lectura del
  escaneo no tenga que tocar el histórico.
- **El criterio de «más barato» usa `price_per_unit` cuando se conoce y `price` cuando no**: sin
  ello, un pack de 6 parece más caro que un brik suelto.
- **No se modelan categorías de producto** (YAGNI): ninguna funcionalidad navega el catálogo por
  jerarquía.

Alternativas descartadas para el origen del catálogo y las categorías:

- **Sin catálogo propio, con búsqueda de texto completo sobre los nombres crudos scrapeados**:
  resolvería el escaneo de precios sin curación manual, pero mata el recomendador por
  co-ocurrencia —sin clave normalizada, «leche sin lactosa», «Leche s/lactosa» y «leche sinlactosa»
  son tres productos distintos y la matriz no converge.
- **Catálogo derivado automáticamente del scraping por agrupación de nombres crudos por
  trigramas**: es lo que haría un sistema real, pero es un mini-proyecto de *entity resolution* con
  riesgo de no converger dentro del plazo.
- **Taxonomía externa importada** (categorías en español de Open Food Facts, taxonomía de
  productos de Google): miles de nodos y jerarquía gratis, pero ruidosa, con traducciones
  irregulares y no pensada para listas de la compra.

Restricción de plazo, la misma que atraviesa `CODING_STANDARDS.md`: sin producto canónico entre
sitios, sin tabla de categorías, sin moderación de emparejamientos.

### Object Relational Mapper

Entity Framework, tooling con LINQ. A no ser que haya algo mejor.

### Postgres Driver

npgsql.entityframeworkcore.postgresql

### Gestión de paquetes

NuGet

### Documentación de API

Documento OpenAPI generado con `Microsoft.AspNetCore.OpenApi` (ya incluido en el proyecto), expuesto
únicamente en el entorno de desarrollo. Nótese que las plantillas de .NET 9 ya no incorporan
Swashbuckle, por lo que la interfaz de exploración —Swagger UI o Scalar— debe añadirse como paquete
aparte si se desea.

## Frameworks externos (librerías)

Interfaz de creación y edición de planos, librería JavaScript: [Gridstack.js](https://gridstackjs.com/)
Web Scraping en backend .Net: [AngleSharp](https://anglesharp.github.io/)
