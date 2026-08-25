# Estructura del proyecto

Estructura de directorios de la aplicación, derivada de las decisiones recogidas en
[stack_tech.md](./stack_tech.md). Este documento describe **dónde va cada cosa**; la justificación
de por qué se eligió cada tecnología y cada arquitectura reside en aquel documento.

La versión anterior de este documento, una plantilla genérica previa a las decisiones de
arquitectura, se conserva en [file_structure_old.md](./file_structure_old.md) a efectos de
comparación.

## Estructura general

``` text
tfg/
├── Backend/                  # API C# / .NET (Clean Architecture)
│   ├── src/
│   └── tests/
├── tfgweb/                   # Aplicación React (SPA, TypeScript)
├── docs/                     # Documentación del TFG y memoria
├── tfgapp.sln                # Solución de Visual Studio
└── README.md
```

Se conservan los nombres de directorio ya existentes (`Backend`, `tfgweb`); la reorganización
afecta a su contenido interno.

---

## 1. Frontend (`tfgweb/`)

SPA con React 19, TypeScript y Vite, organizada como **monolito modular por funcionalidades**. El
criterio de organización es la funcionalidad, no el tipo de fichero: todo lo relativo a los planos
—componentes, llamadas a la API, esquemas de validación, estado— reside junto, en lugar de repartido
entre carpetas `components/`, `services/` y `hooks/` globales.

``` text
tfgweb/
├── public/
│   ├── favicon.svg
│   └── icons.svg
│
├── src/
│   ├── main.tsx                    # Punto de entrada: monta React en el DOM
│   ├── index.css                   # Directiva de Tailwind y tokens de diseño
│   │
│   ├── app/                        # Composición de la aplicación
│   │   ├── App.tsx                 # Componente raíz: proveedores + enrutador
│   │   ├── router.tsx              # Definición de rutas y carga diferida
│   │   ├── providers.tsx           # QueryClientProvider y proveedores globales
│   │   └── layouts/                # AppLayout, AuthLayout
│   │
│   ├── features/                   # Un módulo por área funcional
│   │   ├── auth/
│   │   │   ├── api/                # Hooks de TanStack Query (useLogin, useRegister)
│   │   │   ├── components/
│   │   │   ├── pages/              # LoginPage, RegisterPage, ProfilePage
│   │   │   ├── schemas/            # Esquemas Zod (RN-10, RN-20)
│   │   │   ├── store.ts            # useAuthStore (Zustand + persist)
│   │   │   └── types.ts
│   │   │
│   │   ├── layouts/
│   │   │   ├── api/
│   │   │   ├── components/
│   │   │   │   ├── editor/         # Integración con Gridstack
│   │   │   │   └── viewer/         # Visualización en solo lectura
│   │   │   ├── pages/              # BibliotecaPage, EditorPage, PlanoPage
│   │   │   ├── lib/                # Conversión DTO <-> Gridstack, validación del plano
│   │   │   ├── store.ts            # useEditorStore (plano en edición, herramienta activa)
│   │   │   └── types.ts
│   │   │
│   │   ├── shoppingLists/                 # Listas de la compra
│   │   ├── pointsOfSale/           # Google Maps, suscripciones, comparativa de precios
│   │   └── recommendations/        # Productos recomendados y sugerencia de recetas
│   │
│   ├── components/
│   │   ├── ui/                     # Componentes de shadcn/ui (código propio del repositorio)
│   │   └── common/                 # Componentes compartidos entre funcionalidades
│   │
│   ├── hooks/                      # Hooks transversales (useResponsive, useDebounce)
│   │
│   ├── lib/
│   │   ├── api-client.ts           # Envoltorio de fetch: token JWT, refresco, ProblemDetails
│   │   ├── query-client.ts         # Configuración de TanStack Query
│   │   └── utils.ts                # Utilidad cn() requerida por shadcn/ui
│   │
│   ├── stores/
│   │   └── ui-store.ts             # useUiStore (tema, barra lateral, modales)
│   │
│   ├── types/                      # Tipos compartidos entre funcionalidades
│   └── config/
│       └── env.ts                  # Lectura tipada de las variables VITE_*
│
├── .env.local                      # Variables de entorno (no se versiona)
├── .oxlintrc.json
├── components.json                 # Configuración de shadcn/ui
├── tsconfig.json / tsconfig.app.json / tsconfig.node.json
├── vite.config.ts
└── package.json
```

### Punto de entrada y componente raíz

La responsabilidad de arranque se reparte entre dos ficheros, en lugar de concentrarse en uno:

- `main.tsx` **monta React en el DOM**: `createRoot`, `StrictMode` y la importación de los estilos
  globales. Es el fichero que referencia `index.html` y el único con efectos secundarios sobre
  `document`.
- `app/App.tsx` **compone la aplicación**: envuelve el enrutador con los proveedores globales.

La separación no es meramente estética. Al exportarse `App` como un componente ordinario, las
pruebas de integración pueden renderizar la aplicación completa con `render(<App />)`; si la
composición residiera dentro de `main.tsx`, no habría nada importable, pues ese fichero monta sobre
el DOM al ser evaluado.

```tsx
// src/app/App.tsx
export function App() {
  return (
    <AppProviders>
      <RouterProvider router={router} />
    </AppProviders>
  )
}
```

`AppProviders` contendrá menos elementos de lo habitual porque **Zustand no requiere proveedor**:
los stores se importan directamente allí donde se consumen. Se prevé que agrupe únicamente
`QueryClientProvider`, un `ErrorBoundary` y el `Toaster` de shadcn/ui.

### Reglas de organización

1. **Un módulo de `features/` no importa del interior de otro.** Si dos funcionalidades necesitan
   lo mismo, ese elemento asciende a `components/common/`, `hooks/` o `lib/`. Esta regla es lo que
   evita que el monolito modular degenere en un monolito sin más.
2. **Las páginas se cargan de forma diferida** desde `app/router.tsx` mediante `React.lazy` y
   `Suspense`. Resulta especialmente relevante en `planos/`, cuyo editor arrastra la librería
   Gridstack: no debe descargarse al abrir la pantalla de inicio de sesión.
3. **`components/ui/` no se edita a mano salvo por necesidad.** Son los componentes generados por la
   CLI de shadcn/ui; se personalizan mediante los tokens de diseño definidos en `index.css`.
4. **El estado de servidor no se guarda en Zustand.** Planos, listas, precios y puntos de venta se
   consultan mediante hooks de TanStack Query situados en `features/<x>/api/`. Los stores de Zustand
   contienen exclusivamente estado de cliente.
5. **Los esquemas Zod son la fuente única de los tipos de entrada.** Se definen en
   `features/<x>/schemas/` y el tipo de TypeScript se deriva con `z.infer`, evitando mantener por
   separado el esquema de validación y la interfaz.

### Dependencias principales

```json
{
  "dependencies": {
    "react": "^19",
    "react-dom": "^19",
    "react-router": "^8",
    "@base-ui/react": "^1",
    "lucide-react": "^1",
    "@tanstack/react-query": "^5",
    "zustand": "^5",
    "react-hook-form": "^7",
    "zod": "^4",
    "gridstack": "^13",
    "tailwind-merge": "^3",
    "clsx": "^2",
    "class-variance-authority": "^0.7"
  },
  "devDependencies": {
    "vite": "^8",
    "@vitejs/plugin-react": "^6",
    "babel-plugin-react-compiler": "^1",
    "tailwindcss": "^4",
    "@tailwindcss/vite": "^4",
    "oxlint": "^1",
    "typescript": "~6",
    "vitest": "^4",
    "@testing-library/react": "^16"
  }
}
```

Versiones mayores comprobadas frente al registro de npm en agosto de 2026; conviene reconfirmarlas
en el momento de la instalación.

Los componentes de shadcn/ui se apoyan en las primitivas de Base UI (`@base-ui/react`), que la CLI
añade a medida que se instalan. `components.json` fija el estilo `base-nova`; los ejemplos escritos
para Radix (`asChild`, `Select` sin `items`, `type` en `Accordion`) no son válidos tal cual — ver
`.agents/skills/shadcn/rules/base-vs-radix.md`.

### Diseño responsive

Se emplean los breakpoints por defecto de Tailwind con enfoque *mobile-first* (`sm:` 640px,
`md:` 768px, `lg:` 1024px, `xl:` 1280px), en lugar de definir variables CSS propias.

Consideración específica del editor de planos: Gridstack aplica su propio CSS de posicionamiento
absoluto sobre los nodos que genera. Las utilidades de Tailwind se emplean para el **aspecto del
contenido** de cada celda (color según el tipo de sección, tipografía, iconos), nunca para su
**geometría**, que gestiona la librería. En pantallas estrechas conviene desactivar el arrastre y el
redimensionado (`disableDrag`, `disableResize`) y ofrecer el plano en modo de visualización.

---

## 2. Backend (`Backend/`)

Clean Architecture en cuatro proyectos. La regla de dependencias es
`Api → Application → Domain`, con `Infrastructure → Application`; `Api` referencia a
`Infrastructure` únicamente para registrar servicios en el arranque.

``` text
Backend/
├── src/
│   ├── Tfg.Domain/                 # Sin dependencias de otros proyectos ni de EF Core
│   │   ├── Common/                 # Tipos base, errores de dominio
│   │   ├── Users/                  # User, UserRules (RN-10, RN-20)
│   │   ├── Sessions/               # Session, RefreshToken, SessionRevocationReason (RN-20.3/4/5)
│   │   ├── Catalog/                # CatalogItem, CatalogTerm, ProductAttribute (RN-50)
│   │   ├── Layouts/                # Layout, UserLayout, PoiLayout, Upvote (RN-30, RN-40)
│   │   ├── ShoppingLists/
│   │   ├── PointsOfSale/           # Site, UserSite, Poi
│   │   └── Pricing/
│   │
│   ├── Tfg.Application/            # Un directorio por caso de uso
│   │   ├── Common/
│   │   │   ├── Interfaces/         # IAppDbContext, IPriceScraper, IPlaceLookup,
│   │   │   │                       # IRecipeSuggester, ITokenService, IPasswordHasher
│   │   │   └── Models/             # DTOs compartidos, resultados paginados
│   │   ├── Users/
│   │   │   ├── RegisterUser/       # CU-01: Command, Handler, Validator
│   │   │   ├── LoginUser/          # CU-02
│   │   │   ├── ChangePassword/
│   │   │   └── DeleteAccount/
│   │   ├── Layouts/                # Creación (patrón ID First), edición, vinculación, importación
│   │   ├── ShoppingLists/
│   │   ├── Recommendations/        # Recomendador por co-ocurrencia
│   │   ├── Routing/                # Conversión de plano a grafo y cálculo de rutas
│   │   └── Pricing/                # Orquestación del escaneo y comparativa de precios
│   │
│   ├── Tfg.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs     # Implementa IAppDbContext
│   │   │   ├── CatalogSeeder.cs    # Siembra el vocabulario de atributos y el catálogo inicial
│   │   │   ├── Configurations/     # Configuración con API fluida (una por entidad)
│   │   │   ├── Migrations/         # Migraciones de EF Core
│   │   │   └── Queries/            # Consultas específicas (co-ocurrencia, planos por POI)
│   │   ├── Identity/               # Emisión de JWT, hashing, tokens de refresco
│   │   ├── Scraping/               # AngleSharp: un adaptador por sitio compatible
│   │   ├── Maps/                   # Cliente de la API de Google Maps
│   │   ├── Ai/                     # Cliente del modelo para sugerencia de recetas
│   │   ├── BackgroundJobs/         # PriceScrapingService (BackgroundService)
│   │   └── DependencyInjection.cs  # AddInfrastructure()
│   │
│   └── Tfg.Api/
│       ├── Controllers/            # AuthController, LayoutsController, ShoppingListsController...
│       ├── Middleware/             # ExceptionHandlingMiddleware -> ProblemDetails
│       ├── Program.cs
│       ├── appsettings.json
│       └── appsettings.Development.json
│
├── tests/
│   ├── Tfg.Domain.Tests/           # Invariantes del plano, reglas de negocio
│   ├── Tfg.Application.Tests/      # Casos de uso con dobles de prueba de los puertos
│   └── Tfg.Api.IntegrationTests/   # WebApplicationFactory sobre PostgreSQL, y lo de Infrastructure
│
└── scripts/
    ├── verificacion-esquema.sql    # Comprueba el esquema del catálogo y los precios con datos de prueba
    └── verificacion-sesiones.sql   # Comprueba el canje, la rotación, la revocación y la purga
```

### Reglas de organización

1. **`Tfg.Domain` no referencia ningún paquete de infraestructura.** Las entidades son POCOs; su
   correspondencia con las tablas se configura con la API fluida en
   `Infrastructure/Persistence/Configurations/`. Si aparece un `using Microsoft.EntityFrameworkCore`
   en `Domain`, la arquitectura se ha roto.
2. **Un directorio por caso de uso en `Application`**, nombrado según el `CU-NN` correspondiente de
   [especificacion-funcional.md](./especificacion-funcional.md). Cada uno contiene su comando o
   consulta, su manejador y su validador.
3. **Toda dependencia externa se declara como interfaz en `Application/Common/Interfaces/`** y se
   implementa en `Infrastructure`. Esto permite verificar los casos de uso sin red ni base de datos.
4. **No se define un repositorio genérico.** `Application` accede a los datos a través de
   `IAppDbContext`; se añaden consultas específicas en `Persistence/Queries/` solo donde exista
   complejidad real.
5. **Los controladores no contienen lógica**: validan el modelo de entrada, invocan el manejador
   correspondiente y traducen el resultado a una respuesta HTTP.
6. **No hay proyecto de tests de `Tfg.Infrastructure`.** Los tres de arriba son todos los que hay.
   Lo que necesite probar código de `Infrastructure` —el parseo de la cadena PHC de
   `Argon2PasswordHasher` que exige EC-60.1, el hash de tokens de RN-SEG-02— va en
   `Tfg.Api.IntegrationTests`, que lo alcanza a través de la referencia de `Tfg.Api`. El esquema de
   datos no se prueba ahí: se verifica con los *scripts* de `scripts/`.

### Correspondencia con la especificación

```text
CU-01 Registrar usuario     →  Application/Users/RegisterUser/
RN-10.1/10.2/10.3           →  Domain/Users/UserRules.cs + RegisterUserValidator
Validación del plano        →  Domain/Layouts/Layout.cs  (diseño-tfg.md#planos-validacion)
Query de co-ocurrencia      →  Infrastructure/Persistence/Queries/
```

---

## 3. Base de datos

El esquema —tablas, tipos, claves, índices y consultas— está definido en
[arquitectura-de-datos.md](./arquitectura-de-datos.md), que es su fuente única. No se replica aquí
para evitar divergencias entre documentos.

Las migraciones se generan con EF Core mediante enfoque *code-first* y residen en
`Backend/src/Tfg.Infrastructure/Persistence/Migrations/`; no se escriben scripts SQL a mano. La
traducción de identificadores `PascalCase` a `snake_case` la realiza automáticamente el paquete
`EFCore.NamingConventions`, conforme a las convenciones establecidas en el documento de
arquitectura de datos.

---

## 4. Variables de entorno

### Frontend (`tfgweb/.env.local`)

```text
VITE_API_URL=http://localhost:5058/api
VITE_GOOGLE_MAPS_API_KEY=
```

Todo lo expuesto mediante el prefijo `VITE_` se incrusta en el paquete servido al navegador y es
por tanto público. Ninguna credencial que no deba ser visible puede residir aquí: la clave de Google
Maps ha de restringirse por dominio desde la consola de Google Cloud.

### Backend (`Backend/src/Tfg.Api`)

En desarrollo se emplea el gestor de secretos de .NET (`dotnet user-secrets`) en lugar de
`appsettings.Development.json`, para no versionar credenciales:

```text
ConnectionStrings__DefaultConnection=Host=localhost;Database=tfg;Username=postgres;Password=...
Jwt__Secret=
Jwt__AccessTokenMinutes=15
Jwt__RefreshTokenDays=7
GoogleMaps__ApiKey=
Ai__ApiKey=
```

---

## 5. Comandos

### Frontend

```bash
cd tfgweb
npm run dev
npm run build          # tsc -b && vite build
npm run lint           # oxlint
npx shadcn@latest add <componente>
```

### Backend

```bash
dotnet build tfgapp.sln
dotnet run --project Backend/src/Tfg.Api          # http://localhost:5058
dotnet test

# Migraciones: el proyecto de migraciones y el de arranque son distintos
dotnet ef migrations add <Nombre> -o Persistence/Migrations \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
dotnet ef database update \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

---

## 6. Despliegue

El resultado de `npm run build` (directorio `tfgweb/dist/`) se copia al directorio `wwwroot` de
`Tfg.Api`, de modo que ASP.NET Core sirve tanto los recursos estáticos de la SPA como la API. Se
obtiene así un artefacto único desplegable, sin necesidad de un runtime de Node.js en producción.

Al tratarse de una SPA con enrutado en cliente, el servidor debe reescribir las rutas no
correspondientes a la API hacia `index.html` (`app.MapFallbackToFile("index.html")`); en caso
contrario, recargar la página en una ruta como `/planos/3` devolvería un 404.

---

## 7. Convenciones transversales

Las reglas de código del proyecto —formato, nomenclatura, comentarios, límites entre capas, errores,
tests y trazabilidad— residen en **[CODING_STANDARDS.md](/docs/CODING_STANDARDS.md)**, que es su
fuente única y las identifica como `EC-NN.N`.

Lo que antes describía esta sección se corresponde con:

- Errores de la API en formato `ProblemDetails` → [EC-50.1](/docs/CODING_STANDARDS.md#ec-501-los-errores-de-la-api-se-devuelven-como-problemdetails).
- Validación de cliente frente a la del servidor → [EC-50.3](/docs/CODING_STANDARDS.md#ec-503-la-validación-autoritativa-es-la-del-servidor).
- Renovación del token en `lib/api-client.ts` → [EC-40.7](/docs/CODING_STANDARDS.md#ec-407-el-refresco-del-token-vive-solo-en-libapi-clientts).
- Nomenclatura por lenguaje y serialización JSON → [EC-20.12](/docs/CODING_STANDARDS.md#ec-2012-convenciones-de-forma-por-lenguaje).

Las reglas de organización de las secciones 1 y 2 siguen aquí: describen **dónde va cada cosa**, no
cómo se escribe. La única que además se impone mecánicamente es el aislamiento entre módulos de
`features/`, recogida como [EC-40.3](/docs/CODING_STANDARDS.md#ec-403-un-módulo-de-features-no-importa-del-interior-de-otro).
