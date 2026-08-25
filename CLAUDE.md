# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Qué es este repositorio

TFG (Trabajo de Fin de Grado, GEI - FIC, UDC): aplicación web de listas de la compra + planos de
distribución de supermercados, con escaneo de precios por web scraping, recomendador de productos
por co-ocurrencia y sugerencia de recetas por IA.

**Estado (agosto 2026):** el diseño está completo en `docs/` y el backend tiene ya sus cimientos de
datos en git. Backend: los cuatro proyectos de Clean Architecture y los tres de test compilan sin
avisos; existen `User`, `Argon2PasswordHasher` y `AppDbContext`, y cuatro migraciones —
`InitialCreate` (solo `users`), `AddCatalogAndPricing`, que crea las diez tablas del catálogo
normalizado, los puntos de venta, las ofertas, los precios y las listas de la compra, con la
extensión `pg_trgm`; `AddSessions`, que crea `sessions` y `refresh_tokens`; y `AddLayouts`, que crea
las cinco tablas de planos, POIs, biblioteca y valoraciones (`layouts`, `pois`, `user_layouts`,
`poi_layouts` y `upvotes`)—. `CatalogSeeder` carga en Development el vocabulario de atributos y un
catálogo inicial pequeño; el catálogo completo se redacta en el plan 3, a partir del primer scrape
real. Hay entidades y configuración con API fluida, pero **todavía ninguna lógica de negocio**: sin
manejadores, sin controladores, y en `IAppDbContext` sigue habiendo un único `DbSet`, el de `Users`.
Frontend: el árbol de `features/` está creado con `.gitkeep`, pero `App.tsx` sigue siendo la demo de
Vite. Los `.gitkeep` marcan la estructura prevista: no borrarlos al rellenarla. Antes de implementar
cualquier cosa, lee el documento de diseño correspondiente: la especificación manda sobre el código.

El idioma del proyecto es el **español** — documentación, mensajes de commit y comentarios.

## Comandos

### Frontend (`tfgweb/`, React 19 + Vite + TypeScript)

```bash
cd tfgweb
npm run dev      # servidor de desarrollo Vite
npm run build    # tsc -b && vite build
npm run lint     # oxlint (NO eslint; config en .oxlintrc.json)
npm run preview
npx shadcn@latest add <componente>
```

No hay runner de tests en el frontend. Antes del primer `npm run dev`, copiar `.env.example` a
`.env.local`: `src/config/env.ts` lanza un error si falta `VITE_API_URL`.

### Backend (`Backend/`, ASP.NET Core .NET 9)

```bash
dotnet build tfgapp.sln
dotnet test                                        # 3 proyectos xUnit, hoy vacíos
dotnet run --project Backend/src/Tfg.Api           # http://localhost:5058
dotnet run --project Backend/src/Tfg.Api --launch-profile https  # https://localhost:7148
```

OpenAPI se expone solo en Development (`app.MapOpenApi()`).

### Migraciones y secretos

```bash
dotnet tool restore   # dotnet-ef 9.0.18, fijado en .config/dotnet-tools.json
dotnet ef migrations add <Nombre> -o Persistence/Migrations \n  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
dotnet ef database update         -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<...>" --project Backend/src/Tfg.Api
```

- `-p` (Infrastructure: donde viven las migraciones) y `-s` (Api: quien construye el host) son
  distintos y ambos obligatorios. Sin `-s` no se leen los user-secrets y falla con «Falta la cadena
  de conexión».
- En desarrollo, `ConnectionStrings:DefaultConnection` y `Jwt:Secret` solo existen en los
  user-secrets de `Tfg.Api`; en despliegue, variables de entorno con `__` como separador
  (`ConnectionStrings__DefaultConnection`).
- Nombres de migración en inglés y `PascalCase`, con el verbo delante (`InitialCreate`,
  `AddLayouts`): son identificadores y les aplica EC-10.3.
- `-o Persistence/Migrations` es obligatorio en `migrations add`. Sin él, `dotnet ef` genera en
  `Migrations/` y el build falla: `.editorconfig` exime de IDE0005 e IDE0161 solo a la ruta
  `Backend/src/Tfg.Infrastructure/Persistence/Migrations/*.cs`.
- Detalle operativo (crear rol y BBDD en PostgreSQL 18, revertir migraciones, generar el script SQL
  para la memoria) en `docs/información_desarrollo.md`.

### Memoria (LaTeX)

`docs/memoria.tex` se compila con latexmk (recetas configuradas en `.vscode/settings.json` para
LaTeX Workshop). `docs/memoria/modelo-tfg-fic-v1.6_2223xun/` es la plantilla oficial de la FIC
incorporada tal cual: no editarla, usarla como base.

## Documentos de diseño y cómo se relacionan

Los documentos de `docs/` se referencian entre sí; un cambio en uno normalmente obliga a tocar
otro:

- `diseño-tfg.md` — objetivos, glosario conceptual y catálogo de funcionalidades de usuario. Define
  el vocabulario que usa todo lo demás.
- `especificacion-funcional.md` — casos de uso con ID `CU-NN`. Cada paso que valida algo enlaza a
  la regla de negocio que aplica.
- `logica-de-negocio.md` — reglas de negocio con ID `RN-NN.N`, agrupadas por decenas (RN-10
  validaciones de usuario, RN-20 autenticación). Cada regla lista su **Trazabilidad**: los `CU-NN`
  que la invocan.
- `arquitectura-de-datos.md` — tablas, tipos PostgreSQL, índices y las queries no-CRUD que cada
  tabla necesita.
- `registro-de-verificacion.md` — comandos de compilación, prueba y verificación de este
  repositorio, y qué se ejecutó de verdad para verificar cada plan ya completado.

**Convención de trazabilidad**: al añadir un caso de uso, enlaza las `RN` que invoca; al añadir una
regla, añade el `CU` a su Trazabilidad. Los enlaces son rutas absolutas desde la raíz del repo
(`/docs/logica-de-negocio.md#rn-10-...`). Ambos ficheros tienen una sección `## Plantilla` al
final — úsala como formato. **Ojo:** los enlaces ya escritos siguen apuntando a
`/Documentacion/...`, ruta que ya no existe tras el renombrado; corrige los que toques.

- `stack_tech.md` — decisiones de stack y arquitectura, cada una con su justificación y las
  alternativas descartadas. Es el *por qué*.
- `file_structure.md` — estructura de directorios de `Backend/` y `tfgweb/` derivada de esas
  decisiones, con las reglas de organización que hay que respetar. Es el *dónde va cada cosa*.
- `información_desarrollo.md` — diario de aprendizaje del autor: comandos, conceptos y
  diagnósticos. Duplicar aquí contenido de otros documentos es legítimo y deliberado.

`file_structure_old.md` es la plantilla genérica anterior a las decisiones de arquitectura; se
conserva solo para comparar y no debe seguirse. `anteproyecto/base.md` está desactualizado (dice
Angular; la decisión firme es React).

## Estándares de código

**`docs/CODING_STANDARDS.md` es la fuente única de las reglas de código** (IDs `EC-NN.N`, agrupados
por decenas igual que las `RN`). Léelo antes de escribir código: el enunciado, la justificación y el
modo de verificación de cada regla viven allí y solo allí.

Índice de lo que más te afecta como agente — la decena **EC-80 está escrita para ti**:

| | |
|---|---|
| EC-80.2 | No inventar reglas de negocio: si falta una, preguntar |
| EC-80.3 | Ninguna dependencia nueva sin aprobación explícita |
| EC-80.4 | No reformatear ni refactorizar código ajeno al cambio |
| EC-80.6 | Declarar lo que no se ha compilado ni ejecutado |
| EC-80.7 | No crear documentación ni resúmenes no pedidos |
| EC-60.3 | **No añadir tests por iniciativa propia** (obligatorios solo en los tres sitios de EC-60.1) |

Impuesto mecánicamente por `.editorconfig`, `Backend/Directory.Build.props` (con
`TreatWarningsAsErrors`) y `tfgweb/.oxlintrc.json`. Un `dotnet build` limpio y un `npm run lint`
limpio son parte de terminar un cambio, no un extra.

## Vocabulario del dominio

Términos que aparecen indistintamente en documentación y deben usarse con precisión en el código:

- **Plano** = layout = plano de distribución: esquema en cuadrícula de un punto de venta.
- **POI** / punto de venta / punto de interés: ubicación real, preferentemente identificada por el
  `Place ID` de la API de Google Maps; si no existe en Maps, se guarda su dirección física.
- **[Tu Biblioteca]**: los planos y listas guardados por un usuario, propios o importados de otros.
- Un plano se **vincula** a uno o más POIs; la valoración (upvote) es por par plano-POI, no por
  plano, porque un mismo plano puede ser preciso para un POI y no para otro.
- **Concepto** (`catalog_items`): el nivel de granularidad del recomendador por co-ocurrencia
  («Leche», «Yogur»); no lo confundas con un **término del catálogo** ni con una **oferta**.
- **Término del catálogo** (`catalog_terms`): la entrada del desplegable de autocompletado y el
  léxico del emparejador de scraping («Leche sin lactosa»); un concepto más un conjunto de
  atributos.
- **Oferta** (`site_products`): el producto concreto de un **sitio** (cadena con catálogo en
  línea, no confundir con el POI/punto de venta) con su nombre crudo intacto. No hay identidad de
  producto entre sitios: dos ofertas de dos cadenas nunca son «el mismo producto».
- **Atributo restrictivo / relajable**: un restrictivo (`lactosa`, `gluten`) es un filtro duro que
  el escaneo de precios nunca relaja; uno relajable (`grasa`, `tratamiento`) sí puede incumplirse a
  cambio de una oferta más barata.

## Decisiones de arquitectura ya cerradas

- **Stack**: React 19 + TypeScript + Vite (npm) en el frontend; C# / ASP.NET Core .NET 9 con Entity
  Framework Core y Npgsql en el backend; PostgreSQL como BBDD. Autenticación por JWT.
- **Librerías clave**: Gridstack.js para el editor de planos, AngleSharp para el web scraping.
- **Arquitectura de frontend**: SPA con renderizado en cliente (sin SSR ni RSC: todo queda tras
  login y se evita un runtime Node junto al backend .NET), organizada como monolito modular por
  features, con división de código por rutas para el editor. En despliegue, `dist/` se sirve desde
  el `wwwroot` del backend.
- **Capa visual**: Tailwind CSS v4 + shadcn/ui; los componentes de `ui/` viven en el repositorio, no
  son una dependencia. Las primitivas son **Base UI** (`@base-ui/react`, estilo `base-nova` en
  `components.json`), no Radix: se compone con `render`, no con `asChild`, y varios componentes
  cambian de firma (`Select` exige `items`; `Accordion` y `ToggleGroup` usan `multiple`). Los
  ejemplos de shadcn escritos para Radix no valen tal cual — ver
  `.agents/skills/shadcn/rules/base-vs-radix.md`. React Router en modo declarativo, no en modo
  framework.
- **Instalado hoy en `tfgweb`**: React 19, Tailwind v4, Base UI, lucide, CVA y el React Compiler
  (plugin de Babel en `vite.config.ts`), con alias `@/*` → `src/*`. TanStack Query, Zustand,
  react-hook-form, Zod y Gridstack están **decididos pero no instalados**; AngleSharp tampoco.
- **Estado**: TanStack Query para todo el estado de servidor; Zustand solo para estado de cliente,
  en stores separados (`useAuthStore` con `persist`, `useEditorStore`, `useUiStore`). No usar
  Context para el estado del editor: re-renderiza a todos los consumidores en cada arrastre.
- **Formularios**: react-hook-form + Zod, con los tipos derivados del esquema mediante `z.infer`.
  La relación entre la validación de cliente y la del servidor es la regla EC-50.3.
- **Arquitectura de backend**: Clean Architecture pragmática en cuatro proyectos —`Tfg.Domain`
  (sin dependencias), `Tfg.Application` (casos de uso y puertos), `Tfg.Infrastructure` (EF Core,
  scraping, Maps, IA, JWT), `Tfg.Api` (controladores y composition root). La regla de dependencias
  es `Api → Application → Domain`, con `Infrastructure → Application`; `Api` solo referencia a
  `Infrastructure` para registrar servicios en el arranque. Cada `CU-NN` es un handler de
  `Application`; cada `RN-NN` es una regla de `Domain`.
- **Pragmatismo deliberado**: sin `IRepository<T>` genérico (`Application` declara `IAppDbContext`;
  repositorios específicos solo donde haya consulta compleja), sin MediatR (handlers inyectados
  directamente), y DDD táctico aplicado solo al plano, que se autovalida como objeto de dominio.
- **API**: controladores `[ApiController]`, no Minimal APIs. `Program.cs` ya está así, con
  `AddProblemDetails()`, `UseExceptionHandler()` y un `public partial class Program` declarado para
  `WebApplicationFactory`; el JWT y el servido de la SPA quedan como `TODO` comentados. El formato
  de los errores es la regla EC-50.1.
- **Sesión**: JWT de acceso de vida corta (~15 min) + refresh token persistido y revocable. Un JWT
  no se puede invalidar; la revocación del refresh token es lo que cumple las post-condiciones de
  cierre de sesión y borrado de cuenta.
- **Persistencia**: EF Core code-first, entidades POCO en `Domain` configuradas con API fluida en
  `Infrastructure` (para que el dominio no dependa de EF Core), y `EFCore.NamingConventions` para
  traducir automáticamente a `snake_case`.
- **Scraping**: `BackgroundService` + `PeriodicTimer` en el proceso de la API. Es singleton, así que
  hay que abrir un scope por ejecución con `IServiceScopeFactory` para usar el `DbContext`.
- **Formato del plano**: array JSON de objetos con `id` (0 vacío, 1 entrada, 2 pasillo, 3 zona de
  producto, 4 no transitable, 5 zona de cobro, 6 baños), `posx`, `posy`, `width`, `height`, y
  `products` (array de strings, obligatorio cuando `id` es 3). Estos campos mapean a los atributos
  `gs-x`, `gs-y`, `gs-w`, `gs-h` de Gridstack. Reglas de validación completas en
  `diseño-tfg.md#planos-validacion`. Se almacena como `JSONB`.
- **Nomenclatura de BBDD**: tablas en plural y PK con el nombre corto del concepto, no el nombre
  completo de la tabla: `catalog_items` da `item_id`, `catalog_terms` da `term_id`, `sites` da
  `site_id`, `shopping_lists` da `list_id`. El `snake_case` lo genera `EFCore.NamingConventions`
  (regla EC-20.12).
- **Patrón "ID First"** para los planos: al abrir el editor se crea inmediatamente la fila con
  `is_active = FALSE` y se devuelve el `layout_id` al frontend para permitir autoguardado; el botón
  de guardar pone `is_active = TRUE`. Las filas inactivas con más de un día se purgan.
- **Recomendador**: co-ocurrencia sobre listas de la compra (opción 2 del documento), con posible
  ampliación a perfiles de usuario similares (opción 5).
