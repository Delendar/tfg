> **Documento archivado.** Esta era la plantilla genérica de estructura de proyecto empleada antes
> de cerrar las decisiones de arquitectura recogidas en [stack_tech.md](./stack_tech.md). Se
> conserva como referencia histórica, para poder comparar con la estructura vigente definida en
> [file_structure.md](./file_structure.md). **No debe utilizarse como guía de implementación**: su
> contenido (Angular/axios, esquema de base de datos, estructura de carpetas) ha quedado superado.

# Estructura de Proyecto - Aplicación Web Responsive

Guía para la estructura de directorios, arquitectura y buenas prácticas para una aplicación web full-stack con TypeScript/React (frontend), C#/.NET (backend) y PostgreSQL (base de datos).

## Estructura General del Proyecto

```
dev/
├── frontend/                 # Aplicación React (TypeScript)
├── backend/                  # API C# / .NET
├── docs/                     # Documentación general
├── .env.example              # Variables de entorno ejemplo
├── docker-compose.yml        # Configuración de contenedores (opcional)
└── README.md                 # Descripción del proyecto
```

## 1. Frontend Structure (React + TypeScript)

```
frontend/
├── public/
│   ├── index.html
│   ├── favicon.ico
│   └── assets/               # Imágenes, fuentes, archivos estáticos
│
├── src/
│   ├── App.tsx               # Componente raíz
│   ├── index.tsx             # Punto de entrada
│   ├── index.css             # Estilos globales
│   │
│   ├── components/           # Componentes reutilizables
│   │   ├── common/           # UI genéricos (Button, Input, Modal, etc.)
│   │   ├── layout/           # Layout (Header, Sidebar, Footer, etc.)
│   │   └── features/         # Componentes específicos de features
│   │       └── GridPlanner/  # Componente para Gridstack.js
│   │
│   ├── pages/                # Páginas completas (rutas principales)
│   │   ├── Dashboard.tsx
│   │   ├── Editor.tsx        # Página del editor de planos
│   │   ├── NotFound.tsx
│   │   └── ...
│   │
│   ├── hooks/                # Custom React hooks
│   │   ├── useGridstack.ts   # Hook para Gridstack
│   │   ├── useFetch.ts       # Hook para peticiones HTTP
│   │   └── useResponsive.ts  # Hook para diseño responsive
│   │
│   ├── services/             # Lógica de negocio, APIs
│   │   ├── api.ts            # Configuración axios/fetch
│   │   ├── authService.ts
│   │   ├── dataService.ts
│   │   └── gridstackService.ts  # Integraciones con Gridstack
│   │
│   ├── types/                # Tipos TypeScript compartidos
│   │   ├── index.ts
│   │   ├── models.ts         # Modelos de datos
│   │   └── api.ts            # Tipos de respuestas API
│   │
│   ├── utils/                # Funciones utilitarias
│   │   ├── formatters.ts     # Formateo de datos
│   │   ├── validators.ts     # Validaciones
│   │   └── helpers.ts        # Utilidades generales
│   │
│   ├── store/                # Estado global (Redux, Zustand, Context)
│   │   ├── store.ts
│   │   ├── slices/           # Redux slices o atoms
│   │   └── selectors.ts
│   │
│   ├── styles/               # Estilos globales
│   │   ├── variables.css     # Variables CSS (colores, espaciado)
│   │   ├── responsive.css    # Media queries compartidas
│   │   └── animations.css    # Animaciones reutilizables
│   │
│   └── config/
│       └── constants.ts      # Constantes (URLs, timeouts, etc.)
│
├── .env.local                # Variables de entorno (no committear)
├── .eslintrc.json
├── .prettierrc
├── tsconfig.json
├── vite.config.ts            # Configuración Vite (o webpack)
└── package.json

```

### Frontend - Dependencias Recomendadas
```json
{
  "dependencies": {
    "react": "^18.x",
    "react-dom": "^18.x",
    "react-router-dom": "^6.x",
    "gridstack": "^7.x",
    "axios": "^1.x",
    "typescript": "^5.x"
  },
  "devDependencies": {
    "vite": "^5.x",
    "@vitejs/plugin-react": "^4.x",
    "eslint": "^8.x",
    "prettier": "^3.x"
  }
}
```

## 2. Backend Structure (C# / .NET)

```
backend/
├── src/
│   ├── MyApp.API/            # Proyecto principal (API)
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs
│   │   │   ├── DataController.cs
│   │   │   ├── GridstackController.cs
│   │   │   └── WebScraperController.cs
│   │   │
│   │   ├── Models/
│   │   │   ├── Request/      # DTOs de entrada
│   │   │   ├── Response/     # DTOs de salida
│   │   │   └── Domain/       # Entidades del dominio
│   │   │
│   │   ├── Services/         # Lógica de negocio
│   │   │   ├── GridstackService.cs
│   │   │   ├── ScraperService.cs (usa AngleSharp)
│   │   │   ├── AuthService.cs
│   │   │   └── IService.cs   # Interfaces
│   │   │
│   │   ├── Middleware/       # Middlewares personalizados
│   │   │   ├── ErrorHandlingMiddleware.cs
│   │   │   ├── AuthenticationMiddleware.cs
│   │   │   └── CorsMiddleware.cs
│   │   │
│   │   ├── Program.cs        # Configuración de la app
│   │   ├── appsettings.json
│   │   └── appsettings.Development.json
│   │
│   ├── MyApp.Data/           # Proyecto de datos (EF Core)
│   │   ├── AppDbContext.cs
│   │   ├── Configurations/   # Configuraciones de entidades
│   │   ├── Migrations/       # Migraciones de BD
│   │   └── Repositories/     # Patrón Repository
│   │
│   └── MyApp.Core/           # Proyecto core (lógica compartida)
│       ├── Entities/
│       ├── Interfaces/
│       ├── Exceptions/
│       └── Constants.cs
│
├── tests/
│   ├── MyApp.Tests.Unit/
│   ├── MyApp.Tests.Integration/
│   └── MyApp.Tests.E2E/
│
├── .env
├── appsettings.json
└── MyApp.sln

```

### Backend - Estructura de Carpetas Detallada

**Controllers/** - Endpoints REST
```csharp
[ApiController]
[Route("api/[controller]")]
public class GridstackController : ControllerBase
{
    // GET, POST, PUT, DELETE endpoints
}
```

**Services/** - Lógica de negocio
```csharp
public interface IGridstackService
{
    Task<GridLayout> GetLayoutAsync(int userId);
    Task SaveLayoutAsync(int userId, GridLayout layout);
}

public class GridstackService : IGridstackService
{
    // Implementación usando AngleSharp para web scraping si es necesario
}
```

**Models/** - Estructuras de datos
```
Models/
├── Request/
│   ├── CreateLayoutRequest.cs
│   └── UpdateLayoutRequest.cs
├── Response/
│   ├── LayoutResponse.cs
│   └── ApiResponse.cs
└── Domain/
    ├── User.cs
    ├── GridLayout.cs
    └── GridItem.cs
```

## 3. Base de Datos (PostgreSQL)

```
database/
├── migrations/               # Scripts SQL versionados
│   ├── 001_InitialSchema.sql
│   ├── 002_AddGridLayout.sql
│   └── ...
│
└── seeds/                    # Datos iniciales
    └── seed_data.sql
```

### Entidades Principales
```sql
-- Usuarios
CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    email VARCHAR(255) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Layouts de Gridstack
CREATE TABLE grid_layouts (
    id SERIAL PRIMARY KEY,
    user_id INTEGER REFERENCES users(id) ON DELETE CASCADE,
    layout_data JSONB NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Items del grid
CREATE TABLE grid_items (
    id SERIAL PRIMARY KEY,
    layout_id INTEGER REFERENCES grid_layouts(id) ON DELETE CASCADE,
    position_x INTEGER,
    position_y INTEGER,
    width INTEGER,
    height INTEGER,
    content JSONB
);

-- Índices para optimización
CREATE INDEX idx_users_email ON users(email);
CREATE INDEX idx_grid_layouts_user_id ON grid_layouts(user_id);
```

## 4. Responsiveness & Mobile Design

### Breakpoints CSS Recomendados
```css
/* Variables en styles/variables.css */
:root {
    --breakpoint-mobile: 480px;
    --breakpoint-tablet: 768px;
    --breakpoint-desktop: 1024px;
    --breakpoint-wide: 1280px;
}

/* Media queries */
@media (max-width: 480px) { /* Mobile */ }
@media (min-width: 481px) and (max-width: 768px) { /* Tablet */ }
@media (min-width: 769px) { /* Desktop */ }
```

### Gridstack.js en Responsive
```typescript
// Hook personalizado para Gridstack responsive
export const useGridstack = () => {
    useEffect(() => {
        const options = {
            float: true,
            disableDrag: window.innerWidth < 768,  // Deshabilitar drag en móvil
            disableResize: window.innerWidth < 768,
            cellHeight: window.innerWidth < 768 ? 'auto' : 80,
            margin: 10
        };
        
        GridStack.init(options);
        
        // Escuchar cambios de tamaño
        window.addEventListener('resize', handleResize);
    }, []);
};
```

## 5. Buenas Prácticas

### Frontend

- ✅ **Componentes**: Mantener pequeños y reutilizables
- ✅ **TypeScript**: Usar types estrictos, evitar `any`
- ✅ **Performance**: Lazy loading, code splitting por rutas
- ✅ **Testing**: Jest + React Testing Library
- ✅ **Estilos**: CSS Modules o Tailwind para evitar conflictos
- ✅ **Accesibilidad**: ARIA labels, navegación por teclado
- ✅ **Gridstack**: Guardar estado en base de datos después de cambios
- ✅ **Mobile**: Viewport meta tag, touch events

### Backend

- ✅ **API RESTful**: Endpoints claros, status codes apropiados
- ✅ **Validación**: Validar en servidor, nunca confiar en cliente
- ✅ **Autenticación**: JWT o sesiones, HTTPS obligatorio
- ✅ **CORS**: Configurar correctamente para frontend
- ✅ **Logging**: Registrar errores y eventos importantes
- ✅ **Testing**: Unit tests para servicios, Integration tests para API
- ✅ **AngleSharp**: Usar en background jobs, con timeout

### Base de Datos

- ✅ **Índices**: En columnas frecuentemente consultadas
- ✅ **Migraciones**: Versionadas y reversibles
- ✅ **Constraints**: NOT NULL, UNIQUE, FOREIGN KEY
- ✅ **Backups**: Automated backups en producción

## 6. Variables de Entorno

### .env.example (Frontend)

```
VITE_API_URL=http://localhost:5000/api
VITE_APP_NAME=MyApp
```

### .env.example (Backend)

```
ASPNETCORE_ENVIRONMENT=Development
ASPNETCORE_URLS=https://localhost:5001;http://localhost:5000
ConnectionStrings__DefaultConnection=Host=localhost;Database=myapp;Username=postgres;Password=password
Jwt__Secret=your-secret-key-here
Jwt__ExpiryDays=7
```

## 7. Scripts y Comandos Útiles

### Frontend (package.json)

```json
{
  "scripts": {
    "dev": "vite",
    "build": "tsc && vite build",
    "preview": "vite preview",
    "lint": "eslint src --ext .ts,.tsx",
    "format": "prettier --write src",
    "test": "vitest"
  }
}
```

### Backend (.NET CLI)

```bash
# Crear migraciones
dotnet ef migrations add MigrationName -p src/MyApp.Data

# Aplicar migraciones
dotnet ef database update -p src/MyApp.Data

# Ejecutar proyecto
dotnet run --project src/MyApp.API

# Tests
dotnet test
```

## 8. Deployment

### Docker (Opcional)

```dockerfile
# Frontend
FROM node:18-alpine as frontend-build
WORKDIR /app
COPY frontend .
RUN npm install && npm run build

# Backend
FROM mcr.microsoft.com/dotnet/sdk:7.0 as backend-build
WORKDIR /app
COPY backend .
RUN dotnet publish -c Release

# Production
FROM mcr.microsoft.com/dotnet/aspnet:7.0
COPY --from=backend-build /app/publish .
COPY --from=frontend-build /app/dist ./wwwroot
```

## 9. Flujo de Desarrollo Típico

1. **Frontend**: `npm run dev` - React en hot reload
2. **Backend**: `dotnet run` - API corriendo en localhost:5000
3. **Database**: PostgreSQL ejecutándose localmente
4. **Testing**: `npm test` (frontend) y `dotnet test` (backend)
5. **Build**: `npm run build` (frontend) y `dotnet publish` (backend)

## 10. Seguridad

- 🔒 **HTTPS**: Obligatorio en producción
- 🔒 **CORS**: Especificar origen permitido
- 🔒 **CSRF**: Token CSRF en formularios
- 🔒 **SQL Injection**: Usar EF Core + parameterized queries
- 🔒 **XSS**: Sanitizar inputs en React, validar en backend
- 🔒 **Autenticación**: JWT con expiración corta
- 🔒 **Secrets**: Usar Azure Key Vault o similar en producción
- 🔒 **Validación**: Siempre validar en servidor

## Recursos Adicionales

- [Gridstack.js Documentation](https://gridstackjs.com/)
- [AngleSharp Documentation](https://anglesharp.github.io/)
- [React Best Practices](https://react.dev)
- [C# / .NET Documentation](https://learn.microsoft.com/dotnet)
- [PostgreSQL Best Practices](https://www.postgresql.org/docs/)
