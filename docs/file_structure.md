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
├── Documentacion/            # Documentación del TFG y memoria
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

Los componentes de shadcn/ui incorporan sus propias dependencias de Radix UI (`@radix-ui/react-*`)
a medida que se añaden mediante la CLI.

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
│   │   ├── Layouts/                # Layout, LayoutCell, SectionType — invariantes del plano
│   │   ├── ShoppingLists/
│   │   ├── PointsOfSale/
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
└── tests/
    ├── Tfg.Domain.Tests/           # Invariantes del plano, reglas de negocio
    ├── Tfg.Application.Tests/      # Casos de uso con dobles de prueba de los puertos
    └── Tfg.Api.IntegrationTests/   # WebApplicationFactory sobre PostgreSQL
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
dotnet ef migrations add <Nombre> \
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

- **Errores de la API**: formato `ProblemDetails` (RFC 7807). Los códigos definidos en las reglas de
  negocio (`ERROR_EMAIL_ALREADY_EXISTS`, `ERROR_EMAIL_INVALID`) viajan en el cuerpo de la respuesta
  para que el frontend pueda mostrar el mensaje correspondiente sin interpretar cadenas de texto.
- **Validación**: la validación en cliente mediante Zod mejora la experiencia de usuario, pero la
  autoritativa es siempre la del servidor. Ambas implementan las mismas reglas `RN-NN`.
- **Autenticación**: token de acceso de vida corta en memoria y token de refresco revocable; el
  envoltorio `lib/api-client.ts` intercepta las respuestas 401 y reintenta la petición tras
  renovar el token.
- **Nomenclatura**: `PascalCase` en C#, `camelCase` en TypeScript, `snake_case` en PostgreSQL. La
  serialización JSON entre backend y frontend emplea `camelCase`, que es el comportamiento por
  defecto de ASP.NET Core.
