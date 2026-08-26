# Información

Documento de información para clarificaciones o explicaciones sobre el desarrollo.
El objetivo de este documento es el de acumular información debido a clarificaciones, investigaciones, explicaciones o justificaciones que vayan surgiendo sobre medidas tomadas, razonamientos, tecnologías, formas de uso, etc., en el desarrollo del proyecto.

## Creación de la base de datos y archivos de migración dotnet

Puesta en marcha de la base de datos desde cero. El orden importa: la configuración
(§1) determina con qué rol se conecta EF Core, ese rol y la base de datos hay que
crearlos a mano antes (§2), y solo entonces las migraciones pueden crear las tablas (§3).

### 1. Dónde vive la configuración: `user-secrets`

`AddInfrastructure()` (`Backend/src/Tfg.Infrastructure/DependencyInjection.cs`) lee la
cadena de conexión de la clave de configuración `ConnectionStrings:DefaultConnection` y
lanza `InvalidOperationException` si no la encuentra. Esa cadena **no** está en
`appsettings.json` ni en `appsettings.Development.json` porque contiene una contraseña:
en desarrollo se guarda en el almacén de secretos de usuario (*user-secrets*), que vive
fuera del repositorio y por tanto nunca llega a git.

El almacén se identifica por el `UserSecretsId` declarado en `Tfg.Api.csproj`:

```xml
<UserSecretsId>5d853943-0acc-472d-887d-b283784bd64a</UserSecretsId>
```

Físicamente, en Windows, el fichero es:

```text
%APPDATA%\Microsoft\UserSecrets\5d853943-0acc-472d-887d-b283784bd64a\secrets.json
```

No se edita a mano; se consulta y se modifica con la CLI (siempre apuntando al proyecto
`Tfg.Api`, que es el que declara el `UserSecretsId`):

```bash
# Ver todo lo que hay guardado
dotnet user-secrets list --project Backend/src/Tfg.Api

# Establecer la cadena de conexión
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Port=5432;Database=tfg;Username=tfg_app;Password=<contraseña>" \
  --project Backend/src/Tfg.Api

# Establecer el secreto de firma de los JWT
dotnet user-secrets set "Jwt:Secret" "<cadena aleatoria de al menos 32 bytes>" \
  --project Backend/src/Tfg.Api
```

El resto de la configuración de JWT (`Issuer`, `Audience`, `AccessTokenMinutes`,
`RefreshTokenDays`) sí está en `appsettings.json`, porque no es secreta.

#### Qué rol de PostgreSQL se usa, y cómo cambiarlo

El usuario de PostgreSQL lo decide **exclusivamente** el campo `Username=` de esa cadena
de conexión. No se usa el rol `postgres` por defecto: el proyecto se conecta con un rol
propio y sin privilegios de superusuario, `tfg_app`.

Esa misma cadena la usan dos cosas distintas:

- La API en ejecución, vía `AddDbContext` en `AddInfrastructure()`.
- **La herramienta `dotnet ef`**, en tiempo de diseño. No existe ninguna implementación
  de `IDesignTimeDbContextFactory` en el proyecto, así que `dotnet ef` arranca el host
  del *startup project* (`-s Backend/src/Tfg.Api`), y ese host lee la configuración —
  incluidos los *user-secrets*. Ese es el motivo de que el parámetro `-s` sea
  obligatorio en todos los comandos de migración.

Hay tres formas de decidir el rol, en el orden de precedencia de configuración de
ASP.NET Core (de menor a mayor prioridad):

| Mecanismo | Uso previsto |
| --- | --- |
| `appsettings.json` / `appsettings.Development.json` | No se usa para esto: contiene la contraseña. |
| `dotnet user-secrets set` en `Tfg.Api` | Desarrollo local. Es el mecanismo actual. |
| Variable de entorno `ConnectionStrings__DefaultConnection` | Despliegue y CI. Sobrescribe a las anteriores. El doble guion bajo `__` representa el anidamiento de la clave. |

Además, para un único comando de migración se puede ignorar la configuración por
completo con `--connection`:

```bash
dotnet ef database update \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api \
  --connection "Host=localhost;Port=5432;Database=tfg;Username=tfg_migrator;Password=<contraseña>"
```

Esto es lo que permitiría, más adelante, separar privilegios: un rol con permisos DDL
para aplicar migraciones y `tfg_app` limitado a DML para la ejecución normal de la API.

### 2. Preparación manual del clúster (una sola vez)

EF Core **no puede** crear ni el rol de conexión ni la base de datos: necesita conectarse
a una base de datos existente, con un rol existente, antes de poder ejecutar nada. Los
objetos de nivel de clúster (roles, bases de datos, extensiones) quedan por naturaleza
fuera de su alcance. Este paso se hace a mano, con un superusuario, y se hace una sola vez.

Con `psql` (en Windows, la instalación de PostgreSQL 18 lo deja en
`C:\Program Files\PostgreSQL\18\bin\psql.exe`):

```sql
-- Ejecutar conectado como superusuario (rol postgres)
CREATE ROLE tfg_app WITH LOGIN PASSWORD '<la misma contraseña que en user-secrets>';
CREATE DATABASE tfg OWNER tfg_app;
```

```bash
"C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -h localhost -c "CREATE ROLE tfg_app WITH LOGIN PASSWORD '<contraseña>';"
"C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -h localhost -c "CREATE DATABASE tfg OWNER tfg_app;"
```

Dos detalles que no son opcionales:

- **`OWNER tfg_app` es imprescindible.** Desde PostgreSQL 15, el permiso `CREATE` sobre
  el esquema `public` ya no se concede a `PUBLIC`. Si `tfg_app` solo tuviera `CONNECT`
  sobre la base de datos, la migración fallaría al intentar crear las tablas. Siendo
  propietario de la base de datos, hereda ese permiso a través del rol implícito
  `pg_database_owner`.
- **`tfg_app` se crea deliberadamente sin `CREATEDB` ni `SUPERUSER`.** Es el rol con el
  que se conecta la API en producción; limitar sus privilegios es una medida de
  seguridad, y es también la razón por la que la creación de la base de datos tiene que
  hacerla otro rol.

Comprobación de que el paso ha funcionado:

```bash
psql -U postgres -h localhost -c "\du tfg_app"
psql -U postgres -h localhost -l
```

### 3. Aplicar las migraciones: ejecutar el `Up()`

Los ficheros de `Backend/src/Tfg.Infrastructure/Persistence/Migrations/` **no son scripts
que se ejecuten directamente**. Son código C# que describe el cambio; el SQL solo se
materializa cuando la herramienta `dotnet ef` los ejecuta contra una conexión viva y el
proveedor Npgsql traduce las llamadas a `MigrationBuilder` en DDL de PostgreSQL. De ahí
salen el `character varying(200)`, el `GENERATED BY DEFAULT AS IDENTITY` y los nombres en
`snake_case` (`pk_users`, `ix_users_email`, cortesía de `EFCore.NamingConventions`).

Requisito previo, si no está ya instalada la herramienta:

```bash
dotnet tool install --global dotnet-ef
# o, si ya estuviera instalada en una versión anterior:
dotnet tool update --global dotnet-ef
```

El comando que crea las tablas:

```bash
dotnet ef database update -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

Los dos parámetros son necesarios porque el proyecto de las migraciones y el de arranque
son distintos:

- `-p` (*project*): dónde residen las migraciones y el `DbContext` → `Tfg.Infrastructure`.
- `-s` (*startup project*): de dónde se lee la configuración, es decir, la cadena de
  conexión → `Tfg.Api`.

Al ejecutarlo por primera vez sobre la base de datos vacía, el `Up()` de
`InitialCreate` crea la tabla `users` con sus dos índices únicos (`ix_users_email`,
`ix_users_username`), y EF crea además la tabla `__EFMigrationsHistory`, donde registra
qué migraciones se han aplicado. Gracias a ese registro el comando es idempotente:
volver a lanzarlo no repite nada, solo aplica lo pendiente.

Comandos relacionados:

```bash
# Qué migraciones existen y cuáles están aplicadas
dotnet ef migrations list -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

# Crear una migración nueva tras modificar entidades o configuraciones
dotnet ef migrations add <Nombre> -o Persistence/Migrations \n  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

# Revertir hasta una migración anterior (ejecuta los Down() necesarios)
dotnet ef database update <NombreMigracionAnterior> -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

# Revertir TODAS las migraciones: deja el esquema vacío sin borrar la base de datos
dotnet ef database update 0 -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

# Borrar la base de datos entera (para recrearla hace falta un rol con CREATEDB)
dotnet ef database drop -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

# Deshacer la última migración *no aplicada todavía* (borra sus ficheros)
dotnet ef migrations remove -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

#### Errores frecuentes

| Mensaje | Causa |
| --- | --- |
| `28000: role "tfg_app" does not exist` | No se ha ejecutado el paso §2, o se ejecutó contra otro clúster. |
| `3D000: database "tfg" does not exist` | Falta el `CREATE DATABASE` del paso §2. |
| `42501: permission denied for schema public` | La base de datos se creó sin `OWNER tfg_app` (véase §2). |
| `Falta la cadena de conexión 'ConnectionStrings:DefaultConnection'` | No hay *user-secrets* configurados (§1), o se ha omitido `-s Backend/src/Tfg.Api`. |
| `28P01: password authentication failed` | La contraseña de los *user-secrets* no coincide con la del `CREATE ROLE`. |
| `fail: …Database.Command[20102]` al consultar `__EFMigrationsHistory` | No es un fallo real: la tabla todavía no existe porque no se ha aplicado ninguna migración. EF lo registra, lo captura y responde correctamente `(Pending)`. Desaparece tras el primer `database update`. |

#### Por qué las migraciones no se aplican al arrancar la API

Sería técnicamente posible llamar a `db.Database.Migrate()` en `Program.cs`, pero se
descarta a propósito: obligaría a que el rol de ejecución de la API tuviera permisos DDL
de forma permanente, y con más de una instancia en marcha las migraciones competirían
entre sí. Aplicar migraciones es un paso explícito de despliegue.

### 4. Qué hace cada uno de los tres ficheros de migración

| Fichero | Función |
| --- | --- |
| `20260823193947_InitialCreate.cs` | El cambio en sí: `Up()` crea `users` y los dos índices únicos, `Down()` los elimina. Escrito contra `MigrationBuilder`, que es agnóstico del proveedor, no en SQL. |
| `20260823193947_InitialCreate.Designer.cs` | Instantánea congelada del modelo tal y como estaba en el momento de esta migración. |
| `AppDbContextModelSnapshot.cs` | Instantánea del modelo actual. |

El tercero es el mecanismo que hace que todo esto funcione: cuando se añada la entidad
`Layout` y se ejecute `dotnet ef migrations add`, EF compara las clases de entidad y sus
configuraciones fluidas contra `AppDbContextModelSnapshot.cs` y emite únicamente la
diferencia como migración nueva. Nunca se describe un cambio dos veces.

### 5. Por qué no hay un script de creación escrito a mano

`file_structure.md` §3 ya lo fija: «Las migraciones se generan con EF Core mediante
enfoque *code-first* […] no se escriben scripts SQL a mano». El razonamiento, explícito
para la memoria:

- **Única fuente de verdad.** `User.cs` y `UserConfiguration.cs` definen el esquema. Un
  `.sql` paralelo sería una segunda definición que se desincronizaría en silencio; peor
  aún, la instantánea del modelo de EF discreparía de la base de datos real y la
  siguiente migración generaría una diferencia incorrecta.
- **Contabilidad.** `__EFMigrationsHistory` registra qué migraciones se han ejecutado, de
  modo que `database update` es idempotente y aplica solo lo pendiente. Un script escrito
  a mano no sabe en qué estado está la base de datos.
- **Reversibilidad.** El `Down()` permite volver atrás con
  `dotnet ef database update <MigracionAnterior>`.

### 6. Dónde sí tiene sentido el SQL escrito a mano

En dos sitios, y son de naturaleza distinta:

1. **Objetos de nivel de clúster** — el `CREATE ROLE` y el `CREATE DATABASE` del paso §2.
   Quedan fuera del alcance de EF por definición y se ejecutan una sola vez.
2. **Lo que el modelo de EF no puede expresar** — dentro de una migración, con
   `migrationBuilder.Sql(...)`. En este proyecto aparecerá: el índice GIN sobre la
   columna `JSONB` del plano, las restricciones `CHECK` y los índices de apoyo de la
   consulta de co-ocurrencia. Ponerlo dentro de una migración lo mantiene versionado y
   correctamente ordenado, en lugar de en un fichero suelto que alguien olvida ejecutar.

### 7. Generar el script SQL para la memoria

Si se quiere el DDL como artefacto revisable (un anexo de la memoria, o para entregarlo
en lugar de ejecutar `database update` contra producción):

```bash
# Script completo, desde cero
dotnet ef migrations script \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api -o esquema.sql

# Idempotente: comprueba __EFMigrationsHistory, aplicable en cualquier estado
dotnet ef migrations script -i \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api -o esquema.sql
```

Es una salida generada: hay que regenerarla, no editarla, o se reintroduce el problema de
desincronización descrito en §5.

---

## Migraciones de EF Core: conceptos

### Qué es lo que «migra» una migración

No es el traslado de datos de una base de datos a otra. Una migración lleva **una misma base
de datos de una versión de esquema a la siguiente**, en el sitio: `tfg` pasó de vacía a la
versión `20260823193947_InitialCreate` sin cambiar de servidor, de nombre ni de contenido.
Lo que cambia es su forma.

El eje es el tiempo, no el espacio. Donde sí intervienen varias bases de datos es al desplegar:
la misma secuencia ordenada de migraciones, versionada en git, se reproduce sobre la base de
datos local, la de CI y la de producción para dejarlas con un esquema idéntico.

### El esquema se define de forma acumulativa

El esquema actual es la **suma de todas las migraciones reproducidas en orden**, no la última
de ellas. Por eso las migraciones antiguas nunca se archivan ni quedan obsoletas: si se borra
la que crea `users`, la que después le añade una columna no tiene nada que alterar y una base
de datos nueva falla.

`Migrations/` es un registro que solo crece y en el que todas las entradas siguen vivas. El
prefijo de fecha y hora es lo que garantiza el orden, que importa en cuanto hay claves ajenas.

### `__EFMigrationsHistory`

Tabla que EF Core crea y mantiene para registrar qué migraciones se han aplicado. Es lo que
hace idempotente a `dotnet ef database update`: compara esa tabla con los ficheros de
`Migrations/` y aplica solo lo pendiente.

- `database update` inserta una fila por cada migración aplicada, con su `migration_id` y la
  versión de EF (`product_version`).
- `database update 0` revierte todas las migraciones y deja la tabla **vacía**, no la elimina.
  Cero filas equivale a una base de datos virgen a efectos de EF.
- `database drop` la elimina junto con el resto de la base de datos.

Sus columnas salen en `snake_case` porque `EFCore.NamingConventions` se aplica también a la
propia tabla interna de EF, mientras que el nombre de la tabla se mantiene entrecomillado en
`PascalCase`.

### Cada migración contiene solo el delta

Añadir una columna a `users` no vuelve a describir la tabla: la migración generada contiene
únicamente `migrationBuilder.AddColumn<…>(name: "created_at", table: "users", …)`, que se
traduce a un `ALTER TABLE`. EF calcula ese delta comparando las entidades y sus
configuraciones fluidas contra `AppDbContextModelSnapshot.cs`.

`AppDbContextModelSnapshot.cs` es el único fichero que se sobrescribe en cada `migrations add`,
el único que describe el modelo completo actual, y nunca se ejecuta: existe solo como base de
comparación para el siguiente diff.

### Qué controla el contenido de una migración

`dotnet ef migrations add` no tiene ninguna opción para elegir ficheros ni entidades; `--help` solo
ofrece `-o`, `-n`, `-c`, `-p` y `-s`. La unidad no es «estos ficheros» sino «todo el modelo en este
instante»: el comando compila el ensamblado, construye el modelo de EF y lo compara con
`AppDbContextModelSnapshot.cs`.

De ahí que escribir dos entidades y cablear las dos antes de generar produzca **una** migración con
las dos tablas. Para obtener dos hay que generarlas escalonadas: cablear la primera entidad,
`migrations add`, cablear la segunda, `migrations add`. La segunda lleva solo la tabla nueva, porque
la primera ya está en la instantánea.

Los dos ficheros que gobiernan las migraciones deciden cosas distintas:

| | Dónde vive | Qué decide |
|---|---|---|
| `AppDbContextModelSnapshot.cs` | En el repositorio | Qué entra en la próxima migración que se genere |
| `__EFMigrationsHistory` | En la base de datos | Cuáles de las ya existentes se aplican |

`database update` no fusiona las migraciones pendientes: las aplica una a una, en orden de sello
temporal.

### Qué hace que una entidad esté en el modelo de EF

Que exista el fichero `Upvote.cs` no basta. EF descubre una entidad por tres vías, y con cualquiera
de ellas la entidad queda dentro del modelo:

1. Un `DbSet<Upvote>` declarado en la clase del `DbContext`.
2. Una `UpvoteConfiguration : IEntityTypeConfiguration<Upvote>` que recoja
   `ApplyConfigurationsFromAssembly`.
3. Una propiedad de navegación desde otra entidad que ya esté en el modelo.

Comprobado en este repositorio: comentando `DbSet<User>` en `AppDbContext` y en `IAppDbContext`, y
dejando `UserConfiguration.cs` en su sitio, la migración generada sale con el `Up()` **vacío** —
`users` seguía en el modelo—. Moviendo además `UserConfiguration.cs` fuera del proyecto, la
migración generada contiene `migrationBuilder.DropTable(name: "users")`.

`IAppDbContext` no interviene en esto: es una interfaz de `Tfg.Application` y EF Core no la conoce.
Si se comenta el `DbSet` de la implementación hay que comentarlo también en la interfaz, pero para
que el código compile, no porque afecte al modelo. `User.cs` tampoco interviene: un POCO al que
nadie referencia es invisible para EF.

Con `TreatWarningsAsErrors` activo, comentar un `DbSet` obliga a comentar también su `///` y los
`using` que queden sin usar: CS1587 e IDE0005 son errores de compilación, no avisos.

### Una migración aplicada es inmutable

La identidad de una migración es la cadena completa que guarda
`__EFMigrationsHistory.migration_id`: fecha, hora y nombre — `20260823193947_InitialCreate`.
Tres sitios tienen que coincidir con ella: el nombre de los dos ficheros, el nombre de la
clase parcial en ambos, y el atributo `[Migration("…")]` del `.Designer.cs`.

Si se editan esos tres y no la tabla, EF no encuentra correspondencia, considera la migración
pendiente y vuelve a ejecutar su `Up()` → `42P07: relation "users" already exists`. Renombrar
exige por tanto un cuarto paso manual en **cada** base de datos que ya la tenga aplicada:

```sql
UPDATE "__EFMigrationsHistory"
SET migration_id = '20260810192638_InitialCreate'
WHERE migration_id = '20260823193947_InitialCreate';
```

El prefijo de fecha y hora se conserva intacto: es lo que fija el orden de ejecución.

Editar una migración **todavía no aplicada** es distinto y forma parte del flujo normal —
`dotnet ef migrations remove` la borra sin consecuencias mientras no se haya ejecutado.

### Consolidar migraciones (*squash*)

EF Core no tiene comando de consolidación. La operación es manual: borrar todos los ficheros de
`Migrations/`, regenerar una única migración inicial a partir del modelo actual, y en las bases
de datos que ya existen vaciar `__EFMigrationsHistory` e insertar a mano la fila de la nueva
migración sin ejecutar su DDL, porque el esquema ya es correcto. Las bases de datos nuevas la
aplican con normalidad.

Mientras nada se haya publicado ni contenga datos que conservar, el equivalente barato es
`database update 0`, borrar los ficheros y regenerar.

### Convención de nombres de migraciones

Identificadores en inglés y en `PascalCase`, con el verbo delante, porque una migración nombra
una acción: `InitialCreate`, `AddLayouts`, `AddPointsOfSale`, `RenameEmailColumn`. `InitialCreate`
es además el nombre convencional de EF Core para la migración base.

Los nombres funcionan como el registro de cambios del esquema, así que describen *qué cambió*,
no *qué entidad* estaba implicada.

Tratado formalmente en `docs/superpowers/specs/2026-08-12-coding-standards-design.md` §EC-10
(«Identificadores en inglés; comentarios y documentación en español»).

### Alcance de la migración base del proyecto

Decisión tomada: una única `InitialCreate` con todas las tablas que `arquitectura-de-datos.md`
ya especifica —usuario, sesión JWT, planos, guardados, POI layouts, upvotes, normalización de
productos, listas de la compra, centros compatibles y almacenamiento de precios—, generada de
una sola vez cuando el modelo esté escrito.

Quedan fuera, para migraciones posteriores, las funcionalidades que el `## TO-DO` de
`arquitectura-de-datos.md` todavía no tiene diseñadas: recomendación de recetas por IA y
optimización de rutas dentro de un plano.

Durante la fase de modelado no se genera una migración por tabla: se escriben todas las
entidades y configuraciones, se genera una vez, se revisa el SQL con `migrations script` y se
corrige con `migrations remove` mientras no esté aplicada.

## Clean Architecture en el backend

### Clean Architecture

Forma de organizar el código en capas concéntricas con una única regla: las dependencias apuntan
siempre hacia dentro. Aquí las capas son cuatro proyectos de .NET, y separarlas en proyectos en
lugar de en carpetas hace que la regla la imponga el compilador y no la disciplina.

```text
Tfg.Api ──────────► Tfg.Application ──────────► Tfg.Domain
Tfg.Infrastructure ─► Tfg.Application
```

- `Tfg.Domain`: entidades y reglas de negocio (`RN-NN`). Su `.csproj` no referencia nada, ni
  siquiera un paquete de NuGet.
- `Tfg.Application`: un directorio por caso de uso (`CU-NN`) y los puertos hacia el exterior.
- `Tfg.Infrastructure`: EF Core, scraping, Maps, IA, JWT.
- `Tfg.Api`: controladores y *composition root*. Referencia a `Infrastructure` únicamente para
  registrar servicios en el arranque.

Lo que la arquitectura exige es la dirección de las flechas, no un catálogo de patrones. No pide
repositorios, ni MediatR, ni DDD táctico: los tutoriales que los enseñan juntos mezclan la regla
con una forma concreta de cumplirla.

Tratado formalmente en `stack_tech.md` y en `file_structure.md`.

### Inversión de dependencias

El mecanismo con el que una capa interior usa algo de una capa exterior sin depender de ella: la
interior **declara la interfaz** y la exterior la implementa. Se llama inversión porque la
dependencia de compilación queda al revés que el flujo de ejecución.

```text
Tfg.Application/Common/Interfaces/IPasswordHasher.cs   ← declara el puerto
Tfg.Infrastructure/Identity/Argon2PasswordHasher.cs    ← lo implementa
Tfg.Infrastructure/DependencyInjection.cs              ← ata los dos en el arranque
```

En ejecución, `Application` invoca código que vive en `Infrastructure`. En compilación,
`Infrastructure` referencia a `Application` y nunca al revés. El punto donde se unen es el
*composition root*: `AddInfrastructure()`, llamado desde `Program.cs`.

Lo que se consigue con ella:

- `Domain` y `Application` compilan y se prueban sin PostgreSQL, sin red y sin claves de API.
- Cambiar una implementación —otro algoritmo de hash, otro proveedor de IA— no toca ningún caso de
  uso.
- El acoplamiento inadvertido deja de ser posible: al no referenciar `Domain` a EF Core, no hay
  forma de escribir en el dominio código que dependa del mecanismo de persistencia.

La regla EC-40.5 es la aplicación sistemática de esto: toda dependencia externa entra como interfaz
en `Application/Common/Interfaces/`.

### `IAppDbContext` en vez de `IRepository<T>`

`Application` accede a los datos a través de `IAppDbContext`, que expone los `DbSet` y
`SaveChangesAsync`, y no de un repositorio genérico. Las dos opciones cumplen igual la inversión de
dependencias —la interfaz vive en `Application` y la implementa `Infrastructure`—, así que la
elección no es arquitectónica sino de diseño de API.

Los tres hechos que la deciden:

1. En la terminología de Fowler, `DbSet<T>` **es** el patrón Repositorio y `DbContext` **es** el
   patrón Unidad de Trabajo. Un `IRepository<T>` encima tiene por implementación `_db.Set<T>()`.
2. Un repositorio genérico expone métodos finitos. Cuando hace falta uno que no tiene, o la interfaz
   crece sin techo, o se devuelve `IQueryable<T>` —y entonces el proveedor de consultas de EF Core
   ya está en `Application`, que es lo que el patrón existía para impedir—. No hay tercera salida.
3. La consulta del escaneo de precios (`DISTINCT ON`, el operador `@>`, `jsonb_each_text`) no cabe
   en ninguna interfaz genérica.

Los repositorios específicos sí se usan, y solo donde hay consulta compleja: `IPriceScanRepository`,
nombrado por su función y con un método. Es la forma canónica del patrón —uno por raíz de
agregado—, no la genérica parametrizada por tipo.

Precio de la decisión: `Tfg.Application` referencia el paquete `Microsoft.EntityFrameworkCore`
(9.0.18) porque necesita nombrar el tipo `DbSet<T>`. `Tfg.Domain` sigue sin referenciar nada.

Tratado formalmente en `stack_tech.md`, en las decisiones pragmáticas de la arquitectura de backend.

### `DbSet<User> Users { get; }` en `IAppDbContext`

La línea de la interfaz no interviene en el modelo de EF Core —eso lo hace la configuración, ver
«Qué hace que una entidad esté en el modelo de EF»—. Lo que hace es **conceder acceso**: es la
implementación concreta de la regla de dependencias.

`Tfg.Application` no referencia `Tfg.Infrastructure`, así que un manejador no puede nombrar el tipo
`AppDbContext`: no lo ve. Solo ve `IAppDbContext`. Un `DbSet<T>` que no esté declarado en la
interfaz es inalcanzable desde la capa de aplicación, aunque exista en `AppDbContext` y su tabla
esté creada en la base de datos.

De ahí que las dos declaraciones sean independientes:

| Dónde | Qué hace |
|---|---|
| `AppDbContext` | Asa tipada para consultar la tabla desde `Tfg.Infrastructure` |
| `IAppDbContext` | Autoriza a `Tfg.Application` a llegar a esa misma tabla |
| `*Configuration.cs` | Lo único que mete la entidad en el modelo y genera la tabla |

El consumo desde un manejador de `Application` inyecta la interfaz y consulta con LINQ. EF Core
traduce la expresión a SQL y la ejecuta al materializar (`ToListAsync`, `FirstOrDefaultAsync`,
`AnyAsync`):

```csharp
using Microsoft.EntityFrameworkCore;
using Tfg.Application.Common.Interfaces;

public class GetUserByEmailHandler(IAppDbContext db)
{
    public async Task<User?> HandleAsync(string email, CancellationToken cancellationToken)
    {
        return await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }
}
```

`AsNoTracking()` desactiva el seguimiento de cambios: en una consulta de solo lectura, EF Core no
guarda una copia de cada entidad para detectar modificaciones. Para escribir se muta la entidad o
se llama a `db.Users.Add(...)`, y `db.SaveChangesAsync(cancellationToken)` emite el `INSERT` o el
`UPDATE`.

El sembrador del catálogo no pasa por la interfaz: vive en `Tfg.Infrastructure` y usa `AppDbContext`
directamente. La consulta del escaneo de precios tampoco: va por `IPriceScanRepository`, porque es
SQL en crudo.

Tratado formalmente en `stack_tech.md`, en las decisiones pragmáticas de la arquitectura de backend.

## PostgreSQL: índices GIN

### Índices GIN

GIN (*Generalized Inverted Index*) indexa un valor compuesto por sus elementos: de un `jsonb`,
cada par clave-valor; de un texto con `gin_trgm_ops`, cada trigrama. Cada elemento apunta a la
lista de filas que lo contienen. Eso es lo que permite resolver el operador de contención `@>`
sobre `jsonb`, y `LIKE '%x%'`, `ILIKE` y el operador de similitud `%` de `pg_trgm` sobre texto;
ninguno de ellos puede usar un B-tree.

Que el índice exista no significa que se use: el planificador compara su coste con el de recorrer
la tabla entera, y en una tabla pequeña gana el recorrido completo.

```sql
-- 500 filas, jsonb de dos claves, índice GIN creado y ANALYZE ejecutado
EXPLAIN ANALYZE SELECT * FROM t WHERE attrs @> '{"lactosa":"sin"}';
-- Seq Scan on t  (cost=0.00..11.25 rows=166)  Buffers: local hit=5
```

Esas 500 filas ocupan 40 kB, cinco páginas de 8 kB: leerlas todas evaluando el `@>` cuesta menos
que descender por el índice y volver al montón a por cada coincidencia. Con las mismas columnas y
50 000 filas (≈4 MB) el plan pasa a `Bitmap Index Scan`, tanto con un predicado que selecciona 1 de
cada 97 filas como con uno que selecciona la mitad: aquí pesa mucho más el tamaño de la tabla que
la selectividad del predicado, porque evaluar `@>` fila a fila es caro.

Contrapartida del índice: ocupa espacio y se mantiene en cada `INSERT` y en cada `UPDATE` de la
columna indexada.

Medido sobre PostgreSQL 18 en la base de datos `tfg`, con tablas temporales.

### Declarar índices GIN y extensiones desde EF Core

Los índices y las extensiones se declaran en la configuración con API fluida de
`Tfg.Infrastructure`; lo escrito a mano en el fichero de migración desaparece al regenerarla.

```csharp
// en OnModelCreating
modelBuilder.HasPostgresExtension("pg_trgm");

// en la configuración de la entidad
builder.HasIndex(p => p.Attributes).HasMethod("gin");
builder.HasIndex(t => t.Label).HasMethod("gin").HasOperators("gin_trgm_ops");
```

`HasPostgresExtension` es lo que hace que la migración emita el `CREATE EXTENSION`. Sin esa línea
la clase de operadores `gin_trgm_ops` no existe en la base de datos y el `CREATE INDEX` falla al
aplicar la migración. Los tres métodos los aporta el proveedor
`Npgsql.EntityFrameworkCore.PostgreSQL` (9.0.4 en este proyecto), no EF Core.

Cuando hay dos índices sobre la misma columna, el nombre de modelo en `HasIndex` evita que
el segundo resuelva al primero e intente reconfigurar su tipo.

Tratado formalmente en
`docs/superpowers/specs/2026-08-22-catalogo-y-escaneo-de-precios-design.md`.

### `HasIndex` con modelo y `HasDatabaseName` para dos índices sobre la misma columna

`HasIndex(expresión, nombre)` declara el índice en el modelo de EF Core; `HasDatabaseName(nombre)`
fija su nombre en PostgreSQL. Son dos cosas distintas y en este proyecto hicieron falta las dos
sobre `catalog_terms.label`, que lleva un índice único y otro trigrama.

```csharp
builder.HasIndex(t => t.Label).IsUnique();

builder.HasIndex(t => t.Label, "ix_catalog_terms_label_trgm")
    .HasDatabaseName("ix_catalog_terms_label_trgm")
    .HasMethod("gin")
    .HasOperators("gin_trgm_ops");
```

- Sin el nombre de modelo, `builder.HasIndex(t => t.Label)` resuelve al índice único que ya existe
  sobre esa columna en vez de crear uno nuevo, y el `HasMethod("gin")` encadenado lo convierte en
  GIN: la columna pierde la restricción de unicidad.
- Sin `HasDatabaseName`, la convención autogenera el nombre a partir de tabla y columnas y, al
  chocar con el del índice único, sale `ix_catalog_terms_label1`.
- Antes de fijar `HasDatabaseName`, el `Designer.cs` generado enseñaba que eran llamadas separadas:
  `b.HasIndex(new[] { "Label" }, "ix_catalog_terms_label_trgm").HasDatabaseName("ix_catalog_terms_label1")`.
  Ese ya no es el contenido del repositorio: con el nombre fijado, hoy dice
  `ix_catalog_terms_label_trgm` en las dos llamadas.
- El nombre de modelo solo hace falta cuando hay más de un índice sobre las mismas propiedades. En
  `SiteProductConfiguration`, `HasIndex(p => p.ItemId).HasDatabaseName("ix_site_products_item_id_matched")`
  no lo lleva porque ahí solo se reconfigura el índice que la convención ya crea para la FK.

## PostgreSQL: estadísticas y planes de ejecución

### `ANALYZE`

Comando que recorre una tabla —entera, o por muestreo si es grande— y guarda sus estadísticas para
el planificador: en `pg_class`, `reltuples` (filas) y `relpages` (páginas de 8 kB); en
`pg_statistic`, y por cada columna, la fracción de nulos, los valores más frecuentes, un histograma,
la correlación física y `n_distinct` (cuántos valores distintos hay).

```sql
ANALYZE poi_layouts;
```

- Sin estadísticas de una columna, la selectividad de una igualdad se estima con la constante
  `DEFAULT_EQ_SEL` = 0.005: el planificador supone que `poi_id = <valor>` devuelve el 0,5 % de la
  tabla, sea cual sea su contenido. Con `n_distinct` = 8 sobre 3200 filas, estima 400.
- Ejecutado dentro de una transacción, las filas de `pg_statistic` desaparecen con el `ROLLBACK`,
  pero `reltuples` y `relpages` no: se escriben *in place*, fuera del MVCC. Tras ejecutar y revertir
  `Backend/scripts/verificacion-planos.sql`, `poi_layouts.reltuples` seguía marcando 3200 con la
  tabla vacía.
- No es la opción `ANALYZE` de `EXPLAIN`. Este comando no ejecuta ninguna consulta.

### `EXPLAIN` y `COSTS OFF`

Imprime el árbol de ejecución que el planificador elegiría para una consulta, sin ejecutarla. Se lee
de dentro afuera: las hojas son accesos a tablas (`Seq Scan`, `Index Scan`, `Bitmap Index Scan`) y
los nodos superiores los combinan (`Hash Join`, `Sort`, `Limit`).

```sql
EXPLAIN (COSTS OFF) SELECT … ;
```

- `COSTS OFF` suprime el `(cost=… rows=… width=…)` de cada nodo y deja solo los nombres y la forma
  del árbol. Esos números varían con la máquina, la versión y las estadísticas del momento; sin
  ellos, un plan copiado en la documentación sigue siendo comprobable meses después. Lo que se
  pierde es la estimación de filas, que es justo lo que delata una estadística ausente.
- Con la opción `ANALYZE`, `EXPLAIN (ANALYZE) …` sí ejecuta la consulta y añade filas y tiempos
  reales junto a los estimados. Sobre un `INSERT`, `UPDATE` o `DELETE`, los ejecuta de verdad.
- El plan impreso es siempre el que el optimizador elegiría. Lo que falla sin estadísticas no es el
  `EXPLAIN`, sino la cardinalidad con la que el optimizador decide.

### `ix_poi_layouts_poi_id_num_upvotes`: qué demostró medirlo

El índice `(poi_id, num_upvotes DESC)` de `poi_layouts` se midió con `EXPLAIN (COSTS OFF)` en el
bloque 12 de `Backend/scripts/verificacion-planos.sql`. Costó tres intentos, y cada fracaso dejó un
hecho:

- **Sin `ANALYZE`**: `Bitmap Index Scan` con un `Sort` encima, incluso forzando
  `enable_seqscan = off`. La tabla tenía dos filas y ninguna estadística.
- **Con `ANALYZE` sobre la tabla vacía**: salió el `Index Scan` sin `Sort` que se buscaba, pero con
  `reltuples` = 0 el índice gana por definición. Un experimento cuyo resultado lo garantiza una
  estimación falsa no mide nada.
- **Con 3200 filas sintéticas y `ANALYZE`**: sobre `poi_layouts` en solitario y sin forzar nada, el
  planificador eligió `Index Scan using ix_poi_layouts_poi_id_num_upvotes` sin `Sort`, con 400 de
  las 3200 filas seleccionadas — el 12,5 %, proporción en la que un `Seq Scan` es una alternativa
  seria.

La decisión sobre el modelado es dejar el índice tal cual: sirve el filtro por `poi_id` y entrega
las filas ya ordenadas por `num_upvotes DESC`. Lo que la medición corrigió fue la afirmación
escrita, no el índice. La Query 1 completa —con el `JOIN` a `layouts` filtrando por `is_published`—
sí lleva un `Sort` en esta fixture: sin ningún plano publicado, el planificador prefiere un
`Hash Join`, que no conserva el orden de su lado sondeado. `arquitectura-de-datos.md` pasó de decir
que el índice «la sirve entera desde el índice» a «sirve el filtro y la ordenación sin `Sort`».

Los tres planes, con su salida literal, están en `registro-de-verificacion.md`.

## Npgsql: mapeo de tipos a jsonb

### `EnableDynamicJson()`: opt-in para serializar tipos arbitrarios a jsonb

Npgsql 9 no serializa tipos arbitrarios a `jsonb` de forma predeterminada. Al guardar
un objeto con propiedades `Dictionary<string, string>` mapeadas a `jsonb`, lanza en
tiempo de ejecución ``System.NotSupportedException: Type 'Dictionary`2' required
dynamic JSON serialization, which requires an explicit opt-in``; la compilación
es limpia.

La solución está en `Backend/src/Tfg.Infrastructure/DependencyInjection.cs`:

```csharp
services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(connectionString, npgsql => npgsql
        .ConfigureDataSource(dataSource => dataSource.EnableDynamicJson()))
    .UseSnakeCaseNamingConvention());
```

`EnableDynamicJson()` es un método de `NpgsqlDataSourceBuilder` (paquete `Npgsql` 9.0.3),
no de `NpgsqlDbContextOptionsBuilder`. El enganche que vincula la configuración de EF
Core con la del proveedor ADO.NET es `ConfigureDataSource(Action<NpgsqlDataSourceBuilder>)`,
que aporta `Npgsql.EntityFrameworkCore.PostgreSQL` (9.0.4).

La documentación de `ConfigureDataSource` advierte que sus cambios no se rastrean por EF Core:
si esta acción está escrita en varios sitios con distinta configuración, EF resuelve un
único origen de datos. Soluciones válidas: que el lambda sea idéntico siempre, o construir
el `NpgsqlDataSource` a mano y pasarlo a `UseNpgsql(dataSource)`. No genera migración.

## Color: contraste, WCAG y OKLCH

Vocabulario necesario para leer las decisiones de color del frontend. Los tokens del tema viven
en `tfgweb/src/index.css` y están escritos en OKLCH; los umbrales que deciden qué color puede ir
sobre cuál son los de WCAG.

### Ratio de contraste

Número que mide cuánto se distingue un color de otro cuando uno está encima del otro. Se calcula
a partir de la **luminancia relativa** de cada uno —cuánta luz emite, `0.2126·R + 0.7152·G +
0.0722·B` sobre los canales linealizados— con la fórmula `(Lclara + 0.05) / (Loscura + 0.05)`.

- El rango va de **1:1** (dos colores idénticos) a **21:1** (negro puro sobre blanco puro).
- Es **simétrico**: `#4272FF` sobre blanco y blanco sobre `#4272FF` dan el mismo 4.13:1. Cambiar
  cuál es el fondo y cuál el texto no altera el número.
- El `0.05` de la fórmula representa la luz ambiente que refleja la pantalla. Es lo que impide
  que el ratio se dispare a infinito contra el negro absoluto.

### Los umbrales de WCAG

WCAG (*Web Content Accessibility Guidelines*) fija el ratio mínimo según el tamaño del texto y
según si el elemento es texto o no. Los tres que se usan en este proyecto:

| Caso | Mínimo | Criterio |
|---|---|---|
| Texto normal | **4.5:1** | 1.4.3 (nivel AA) |
| Texto grande | **3:1** | 1.4.3 (nivel AA) |
| Elemento no textual | **3:1** | 1.4.11 |
| Texto normal, nivel exigente | **7:1** | 1.4.6 (nivel AAA) |

«Texto grande» significa 18 pt (24 px) o 14 pt en negrita (18.66 px) en adelante. «Elemento no
textual» son bordes, iconos y anillos de foco que **comunican estado**: si el borde es puramente
decorativo y quitarlo no perdería información, no tiene mínimo.

### OKLCH: `L`, `C` y `H`

Espacio de color en el que están escritos los tokens de `index.css`. Tres componentes:

- `L` — claridad percibida, de `0` (negro) a `1` (blanco).
- `C` — croma: `0` es gris puro y el valor sube cuanto más saturado. En la práctica rara vez
  pasa de `0.4`.
- `H` — tono, en grados de `0` a `360`.

Su utilidad frente a HSL es que `L` es **perceptualmente uniforme**: dos colores con la misma `L`
se ven igual de claros aunque sean de tonos distintos, cosa que en HSL no ocurre. Por eso, para
oscurecer un color conservando su identidad, se baja `L` y se dejan `C` y `H` intactos.

### La claridad de OKLCH no es la luminancia de WCAG

Son dos magnitudes distintas y no se pueden intercambiar: la `L` de OKLCH modela cómo percibe el
ojo la claridad, y la luminancia de WCAG es una suma ponderada de los canales físicos. Con la
misma `L` y el mismo `C`, cambiando solo el tono, el contraste sobre blanco varía:

| OKLCH | Color | Sobre blanco |
|---|---|---|
| `oklch(0.60 0.15 72.8)` | `#B56E00` | 4.04:1 |
| `oklch(0.60 0.15 207.5)` | `#0097AE` | 3.49:1 |
| `oklch(0.60 0.15 265.8)` | `#557BD9` | 4.04:1 |
| `oklch(0.60 0.15 43.7)` | `#C75D29` | 4.19:1 |

La consecuencia práctica es que no existe un valor de `L` que garantice cumplir 4.5:1: hay que
convertir a sRGB y medir. Los valores de EC-20.14 se obtuvieron bajando `L` en pasos hasta
cruzar el umbral, no despejándolo de una fórmula.

### Por qué la paleta Glowing Horizon no sirve como color de texto

Los cuatro colores son claros, así que su luminancia se parece a la del blanco y el contraste
contra él es bajo:

| Color | Sobre blanco | Como relleno, con texto `#252525` encima |
|---|---|---|
| `#FFB343` | 1.78:1 | 8.60:1 |
| `#42EAFF` | 1.45:1 | 10.54:1 |
| `#4272FF` | 4.13:1 | — |
| `#FF7E42` | 2.53:1 | 6.07:1 |

Ninguno llega a 4.5:1 sobre blanco, ni siquiera el azul. Invertidos —el color como fondo y el
texto oscuro encima— los mismos colores rinden entre 6:1 y 10.5:1, porque entonces la diferencia
de luminancia se mide contra el gris oscuro y no contra el blanco. De ahí el reparto del tema:
la paleta va en rellenos y decoración, y el texto interactivo usa una variante oscurecida del
azul.

Tratado formalmente en `docs/CODING_STANDARDS.md` EC-20.14 y en `stack_tech.md`, §Paleta de color.

### Calcular el ratio de contraste

Script mínimo, sin dependencias, para comprobar un par de colores antes de usarlos:

```python
def luminancia(hexa):
    hexa = hexa.lstrip('#')
    canales = [int(hexa[i:i+2], 16) / 255 for i in (0, 2, 4)]
    lineal = [c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4 for c in canales]
    return 0.2126 * lineal[0] + 0.7152 * lineal[1] + 0.0722 * lineal[2]

def contraste(a, b):
    clara, oscura = sorted([luminancia(a), luminancia(b)], reverse=True)
    return (clara + 0.05) / (oscura + 0.05)

print(contraste('#3D6BF8', '#FFFFFF'))   # 4.5094 -> cumple el 4.5:1 de texto normal
```

Para pasar de OKLCH a hexadecimal hace falta además la conversión OKLab → sRGB; el navegador ya
la hace, así que en las herramientas de desarrollo el valor calculado de un `oklch(...)` aparece
directamente en `rgb()`.

## Hasheo de tokens de refresco

### Por qué Argon2id no vale para un token de refresco

Un token de refresco es un secreto opaco que el cliente envía con cada solicitud para renovar
su sesión. Argon2id genera un *salt* aleatorio para cada fila, de modo que hashear el mismo
token dos veces produce cadenas distintas: el hash no es determinista.

Eso crea un problema de búsqueda. Sin determinismo no se puede localizar la fila del token
mediante un índice: habría que recorrer la tabla entera verificando fila a fila, y cada
verificación cuesta 19 MB de memoria y ~50 ms, multiplicado por todas las sesiones vivas. Eso
es un vector de denegación de servicio.

La alternativa de enviar el `token_id` junto al secreto —con formato `<id>.<secreto>`— permite
traer una sola fila, pero sigue pagando el coste de Argon2id: 19 MB y ~50 ms en cada refresco.
Con un token de acceso de vida corta (15 minutos), eso significa una petición por cuarto de
hora y usuario activo, encarecida sin comprar nada de seguridad a cambio.

### El argumento de la entropía

Argon2id existe para proteger secretos de baja entropía. Una contraseña humana está en un
diccionario finito, así que el coste computacional es lo único que frena la fuerza bruta
offline: un atacante puede intentar millones de palabras por segundo si cada intento es
instantáneo.

Un token de refresco son 32 bytes generados con `RandomNumberGenerator`: no existe diccionario,
no es viable construir una tabla arcoíris sobre 2^256, y ni siquiera con un hash instantáneo
se puede invertir. El hash lento no detiene ningún ataque realista: encarece la operación
legítima, la del servidor, y deja igual de imposible la del atacante.

### Lo que se hace en su lugar

El token se genera con `RandomNumberGenerator` de .NET: 32 bytes de un generador
criptográficamente seguro, codificados en Base64Url (43 caracteres). Eso es lo único que ve
el cliente, y no viaja en cada petición: solo cuando el token de acceso ha caducado.

En base de datos se guarda su SHA-256 en hexadecimal, ocupando `varchar(64)`, con un índice
UNIQUE. Ese índice cumple dos funciones: es a la vez el mecanismo de búsqueda para validar el
refresco y la garantía de que no hay duplicados.

Se estudió usar HMAC-SHA256 con una clave de servidor: mantendría el determinismo y evitaría
que un volcado de BBDD en solo lectura permitiese verificar candidatos. Pero con 256 bits de
entropía el atacante no tiene candidatos que probar; la ventaja de seguridad es marginal. El
precio es mantener una clave adicional cuya rotación cerraría todas las sesiones abiertas. Se
descartó.

### Por qué aquí no hace falta comparación en tiempo constante

En contraseñas sí es obligatorio (`CryptographicOperations.FixedTimeEquals`, regla RN-SEG-01)
porque el candidato es adivinable. Una comparación ingenua aborta en el primer carácter que
no coincide, y ese tiempo de respuesta filtra información aprovechable: «¿acerté el primer
carácter?», «¿y el segundo?». Aquí la
comparación la hace el índice de PostgreSQL, una operación de nivel de BBDD sobre el hash
SHA-256. Una fuga temporal en esa comparación no revela el token: invertir SHA-256 sigue
siendo inviable.

### Consecuencia sobre RN-SEG-01

RN-SEG-01 prohíbe «SHA-256 simple» sin acotar a qué tipo de secreto se refiere. Esa prohibición
está escrita para contraseñas de usuario; hay que acotarla explícitamente, o el documento se
contradice al escribir esto. La distinción es correcta y no una excepción de conveniencia:
lo que decide el algoritmo de protección es la entropía del secreto que se va a proteger.
