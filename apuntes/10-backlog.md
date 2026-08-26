# Backlog kanban

> Documento 10 de los apuntes. **No es documentación del proyecto.** El *porqué* del orden está en
> [`09-roadmap.md`](./09-roadmap.md); aquí está el *qué*, tarjeta a tarjeta, listo para volcar a un
> tablero.

---

## Cómo se usa este tablero

### Las columnas

```
┌──────────┐ ┌──────────────┐ ┌──────────┐ ┌───────────┐ ┌────────┐
│ BACKLOG  │ │ LISTO        │ │ EN CURSO │ │ EN        │ │ HECHO  │
│          │ │ PARA EMPEZAR │ │          │ │ VERIFICA- │ │        │
│ sin      │ │              │ │ WIP ≤ 1  │ │ CIÓN      │ │        │
│ orden    │ │ dependencias │ │          │ │           │ │        │
│ fijo     │ │ resueltas    │ │          │ │ WIP ≤ 2   │ │        │
└──────────┘ └──────────────┘ └──────────┘ └───────────┘ └────────┘
```

**«Listo para empezar» es la columna que importa.** Una tarjeta solo entra ahí cuando *todas* sus
dependencias están en «Hecho». Si el tablero se queda sin nada en esa columna, no es que no haya
trabajo: es que estás bloqueado por una decisión de diseño, y eso hay que verlo, no descubrirlo a
mitad de una implementación.

**El WIP de «En curso» es 1.** Eres una persona. Dos tarjetas a la vez en un TFG significa dos
tarjetas a medias en diciembre. El límite de 2 en «En verificación» existe porque hay tarjetas que
—como CU-16— se quedan legítimamente esperando a otra fase para poder verificarse del todo.

### Definición de «Hecho»

Una tarjeta de código no se mueve a «Hecho» hasta que se cumplen las cinco:

1. `dotnet build tfgapp.sln` sin avisos (recuerda `TreatWarningsAsErrors`).
2. `npm run lint` limpio, si tocó frontend.
3. `dotnet test` en verde, si la tarjeta tenía tests **obligatorios** por EC-60.1.
4. Verificación manual ejecutada y **anotada en `docs/registro-de-verificacion.md`**, siguiendo el
   formato de los tres planes ya registrados.
5. Trazabilidad al día: si tocaste un CU, sus RN lo citan; si tocaste una RN, su Trazabilidad cita
   el CU. Y si el enlace apuntaba a `/Documentacion/...`, corregido.

Los puntos 4 y 5 son los que se olvidan. El 4 es la mitad del capítulo de validación de la memoria;
escribirlo al terminar cada tarjeta cuesta cinco minutos y reconstruirlo en junio cuesta una semana.

### Anatomía de una tarjeta

```
### `ID` Título
**Fase** · **Talla** · **Depende de:** …
**Reglas:** las RN que implementa
**Toca:** los ficheros o directorios principales
**Hecho cuando:** criterios de aceptación comprobables
```

### Leyenda de las marcas

| Marca | Significado |
|---|---|
| `CU-NN` | Caso de uso **escrito** en `especificacion-funcional.md` |
| `CU-NN*` | Caso de uso **que aún no existe**. El número es provisional; hay que escribirlo primero |
| `[ESP]` | Tarjeta de especificación, no de código. **Bloquea su épica entera** |
| `[DEC]` | Decisión pendiente que fija un contrato |
| `[DEP]` | Añade una dependencia → requiere aprobación explícita (**EC-80.3**) |
| `[TEST]` | Lleva tests **obligatorios** por EC-60.1. No son iniciativa propia |
| `[SPIKE]` | Código desechable. Sin tests, sin integrar, no entra en `main` |
| `[CU-05]` | **Al terminar, revisar el borrado de cuenta.** Aparece en toda tarjeta que cree datos de usuario |
| Talla | S ≈ una sesión de trabajo · M ≈ dos o tres · L ≈ una semana o más |

---

# ÉPICA 0 — Andamiaje transversal (F0)

Ocho tarjetas que no producen ni una pantalla. Son las que, si llegan tarde, obligan a reabrir todo
lo demás.

### `DEC-01` Decidir cómo identifica el servidor «la sesión actual»
**F0** · **S** · **Depende de:** nada
**Reglas:** RN-20.5
**Toca:** `docs/logica-de-negocio.md`
**Hecho cuando:**
- [ ] Elegida una de las dos vías de [`04-sessions-vs-jwt.md`](./04-sessions-vs-jwt.md) §5: el
      cliente envía el secreto del token de refresco, o el JWT lleva un `sid`.
- [ ] Contrastada con EC-40.7 (si se eligió la primera) o asumido que el `sid` es legible en el
      cuerpo del JWT, que es base64, no cifrado (si la segunda).
- [ ] Escrita en RN-20.5, no solo decidida mentalmente.

> Va la primera porque fija el contrato del token, y el emisor de tokens es `INF-04`.

### `DEC-02` Fijar el idioma de los segmentos de URL
**F0** · **S** · **Depende de:** nada
**Toca:** `docs/CODING_STANDARDS.md`
**Hecho cuando:**
- [ ] Añadido a EC-10.3 (que hoy cubre tipos, métodos, variables, tablas y ficheros, pero **no**
      rutas HTTP).
- [ ] Elegido inglés o español y justificado en una frase.

> Cambiarlo con ocho controladores escritos es cambiar ocho contratos públicos.

### `INF-01` Ampliar `IAppDbContext` para la épica de cuenta
**F0** · **S** · **Depende de:** nada
**Toca:** `Tfg.Application/Common/Interfaces/IAppDbContext.cs`
**Hecho cuando:**
- [ ] Añadidos `Sessions` y `RefreshTokens`. **Solo esos dos.**
- [ ] Comprobado que `AppDbContext` sigue implementando la interfaz sin cambios.

> No añadas los 18 de golpe. Esa interfaz es el inventario de lo que la lógica de negocio toca de
> verdad; rellenarla entera la convierte en ruido. Cada épica amplía la suya.

### `INF-02` `AppExceptionHandler` y formato de error
**F0** · **M** · **Depende de:** nada
**Reglas:** EC-50.1
**Toca:** `Tfg.Api/Middleware/`, `Program.cs`
**Hecho cuando:**
- [ ] Un `IExceptionHandler` registrado con `AddExceptionHandler<>()`. El `app.UseExceptionHandler()`
      que ya está en `Program.cs` lo activará solo.
- [ ] Las excepciones de dominio se traducen al `ProblemDetails` de EC-50.1 con el código correcto.
- [ ] Las excepciones no previstas dan 500 **sin filtrar la traza** al cliente.

### `INF-03` Cadena de autenticación JWT
**F0** · **M** · **Depende de:** DEC-01
**Toca:** `Program.cs`, `appsettings.json`, user-secrets
**Hecho cuando:**
- [ ] `AddAuthentication().AddJwtBearer(...)` con sus `TokenValidationParameters`.
- [ ] **`app.UseAuthentication()` añadido ANTES de `app.UseAuthorization()`.**
- [ ] Opciones de `Jwt` por patrón de opciones con `ValidateOnStart()`: si falta `Jwt:Secret`, la
      aplicación **no arranca**, no falla en la primera petición.
- [ ] Un 401 sin token devuelve `ProblemDetails`, no un cuerpo vacío.

> **Arregla el fallo latente del repositorio.** Hoy `UseAuthorization()` está solo. En cuanto exista
> un `[Authorize]`, devolvería 401 siempre, con token válido, sin ningún mensaje que oriente.

### `INF-04` Emisión de JWT y de tokens de refresco
**F0** · **M** · **Depende de:** DEC-01, INF-03
**Reglas:** RN-SEG-02
**Toca:** `Application/Common/Interfaces/ITokenService.cs`, `Infrastructure/Security/`
**Hecho cuando:**
- [ ] Puerto en `Application`, implementación en `Infrastructure`.
- [ ] JWT de ~15 min con las *claims* que fije DEC-01.
- [ ] Token de refresco generado y almacenado **exactamente** como manda RN-SEG-02 — que no usa
      Argon2id, y el documento explica por qué.
- [ ] `[TEST]` La serialización del formato del token de refresco, por EC-60.1 punto 3.

### `INF-05` Arnés de tests de integración
**F0** · **M** · **Depende de:** INF-02, INF-03
**Toca:** `Backend/tests/Tfg.Api.IntegrationTests/`
**Hecho cuando:**
- [ ] `WebApplicationFactory<Program>` en marcha — para eso existe el `public partial class Program;`.
- [ ] Decidido y documentado contra qué base de datos corren: PostgreSQL de test o en memoria.
- [ ] Un test verde que llama a un endpoint protegido sin token y comprueba 401 **con cuerpo**.

### `INF-06` `TimeProvider` inyectado
**F0** · **S** · **Depende de:** nada
**Toca:** `Program.cs`, todo lo que vaya a leer la hora
**Hecho cuando:**
- [ ] `TimeProvider.System` registrado como singleton.
- [ ] Convenido que **ningún manejador llama a `DateTime.UtcNow` directamente**.

> Sin esto no puedes probar la caducidad de una sesión sin dormir el test 15 minutos. Y lo vas a
> necesitar en RN-20.4, RN-30.3 y RN-70.4.

---

# ÉPICA 1 — Cuenta y sesión (F1)

### `CU-01` Registro de usuario
**F1** · **M** · **Depende de:** INF-01, INF-02, INF-04, INF-05 · `[CU-05]`
**Reglas:** RN-10.1, RN-10.2, RN-10.3, RN-SEG-01
**Toca:** `Application/Users/RegisterUser/`, `Api/Controllers/`
**Hecho cuando:**
- [ ] Unicidad de nombre de usuario (RN-10.1) y de correo (RN-10.2) comprobadas **en el servidor**,
      no solo en el cliente.
- [ ] Formato de correo validado según RN-10.3.
- [ ] Contraseña hasheada con el `Argon2PasswordHasher` que ya existe.
- [ ] Los tres errores devuelven `ProblemDetails` distinguibles entre sí.
- [ ] El usuario queda registrado; **iniciar sesión es CU-02**, no parte de esta tarjeta.

### `CU-02` Inicio de sesión
**F1** · **L** · **Depende de:** CU-01
**Reglas:** RN-10, RN-20.2, RN-20.3, RN-20.4, RN-SEG-02
**Toca:** `Application/Users/LoginUser/`
**Hecho cuando:**
- [ ] Credenciales verificadas contra el hash (RN-20.2).
- [ ] Se crea la **fila de `sessions`** y el **primer `refresh_token`** de la familia, en un único
      `SaveChangesAsync` (RN-20.3).
- [ ] Credenciales incorrectas dan una respuesta que **no distingue** «usuario no existe» de
      «contraseña mal».
- [ ] El tope absoluto de 30 días queda en `sessions`, no en el token de refresco — es lo que
      justifica que la tabla exista ([`04-sessions-vs-jwt.md`](./04-sessions-vs-jwt.md) §4).

### `INF-07` Endpoint de refresco y rotación
**F1** · **L** · **Depende de:** CU-02 · **⚠ sin CU escrito**
**Reglas:** RN-20.4
**Toca:** `Application/Sessions/RefreshSession/`
**Hecho cuando:**
- [ ] La rotación reclama el token viejo de forma **atómica**, con un `UPDATE … WHERE`
      condicional (`ExecuteUpdateAsync`), no con leer-comprobar-escribir. Dos peticiones simultáneas
      no pueden ganar las dos.
- [ ] **Detección de reutilización**: presentar un token ya rotado revoca la familia entera con un
      solo `UPDATE`, marcando el motivo.
- [ ] Respetado el tope absoluto de la sesión: refrescar **no** lo extiende.
- [ ] Anotado en el backlog: o se le escribe un `CU-NN`, o se documenta en
      `especificacion-funcional.md` por qué esta operación no tiene caso de uso.

> Es la tarjeta más difícil de la épica y no tiene caso de uso que la respalde. Es un hueco real de
> la especificación, no un descuido del backlog.

### `CU-03` Cierre de sesión
**F1** · **S** · **Depende de:** INF-07, DEC-01
**Reglas:** RN-20.5
**Toca:** `Application/Sessions/Logout/`
**Hecho cuando:**
- [ ] Se revoca **la familia actual**, no todas.
- [ ] Verificado que las otras sesiones del mismo usuario siguen vivas.
- [ ] Entendido y anotado que el JWT ya emitido **sigue siendo válido hasta que caduque**: lo que se
      revoca es la capacidad de renovarlo.

### `CU-06` Visualizar datos del usuario
**F1** · **S** · **Depende de:** INF-03
**Reglas:** ninguna (no enlaza ninguna RN)
**Toca:** `Application/Users/GetProfile/`
**Hecho cuando:**
- [ ] Lectura con `AsNoTracking` y **proyección con `Select`**: no devuelvas la entidad `User`, que
      lleva el hash de la contraseña dentro.
- [ ] Primer `[Authorize]` de punta a punta funcionando.

> El caso de uso más simple del proyecto. Úsalo justo para eso: validar que la cadena de
> autenticación de INF-03 funciona de verdad, con la menor cantidad de lógica posible por medio.

### `CU-04` Cambio de contraseña
**F1** · **M** · **Depende de:** CU-03
**Reglas:** RN-20.5, RN-SEG-01
**Toca:** `Application/Users/ChangePassword/`
**Hecho cuando:**
- [ ] Exigida la contraseña actual antes del cambio.
- [ ] Se revocan **todas las sesiones menos la actual**, con el motivo correspondiente.
- [ ] Verificado con **tres** sesiones abiertas: la que cambia sigue viva, las otras dos caen.

> El caso difícil de RN-20.5: «todas menos esta» exige que el servidor sepa cuál es «esta». Si
> DEC-01 no está cerrada, esta tarjeta no puede empezar.

### `CU-05` Borrado de cuenta
**F1** · **L** · **Depende de:** CU-04
**Reglas:** RN-70.1, RN-70.2, RN-70.3, RN-30.1, RN-40.2
**Toca:** `Application/Users/DeleteAccount/`
**Hecho cuando:**
- [ ] Datos personales eliminados; lo que el sistema necesita conservar, **anonimizado** según
      RN-70.1.
- [ ] Comprobado que **no queda ninguna tabla auxiliar** que permita reconstruir el vínculo. Un
      seudónimo estable **no** cumple la regla.
- [ ] Todas las sesiones y tokens de refresco revocados.
- [ ] **Anotado en el propio código**, con comentario, que esta tarjeta se revisa cada vez que
      aparece una tabla nueva con datos de usuario.

> Hoy solo alcanza a `users`, `sessions` y `refresh_tokens`. Las tarjetas marcadas `[CU-05]` en el
> resto del backlog son las que obligan a volver aquí. Que se repita la marca es intencionado.

---

# ÉPICA 2 — Frontend base (F2)

### `FE-01` Instalar el stack decidido `[DEP]`
**F2** · **S** · **Depende de:** nada
**Toca:** `tfgweb/package.json`
**Hecho cuando:**
- [ ] **Aprobado explícitamente por ti** (EC-80.3), aunque `stack_tech.md` ya los tenga decididos.
      Decidido ≠ aprobado para instalar.
- [ ] Instalados TanStack Query, Zustand, react-hook-form y Zod.
- [ ] Colocados en `dependencies` o `devDependencies` según corresponda — y de paso, si te apetece,
      corregidos los tres que hoy están mal (`07-configuracion-frontend.md` §1.3).
- [ ] `npm run build` y `npm run lint` limpios.

### `FE-02` Enrutado y armazón de la aplicación
**F2** · **M** · **Depende de:** FE-01
**Toca:** `src/app/`, `src/App.tsx`
**Hecho cuando:**
- [ ] React Router en **modo declarativo**, no en modo framework.
- [ ] `App.tsx` deja de ser la demo de Vite.
- [ ] Rutas públicas y protegidas separadas.
- [ ] Los `.gitkeep` de `features/` **siguen ahí** donde el directorio sigue vacío.

### `FE-03` Cliente HTTP con refresco automático
**F2** · **L** · **Depende de:** FE-02, INF-07
**Toca:** `src/lib/`, `src/stores/useAuthStore.ts`
**Hecho cuando:**
- [ ] Un 401 dispara el refresco y **reintenta** la petición original.
- [ ] **Dos peticiones que caducan a la vez disparan UN solo refresco**, no dos. Si disparan dos, la
      segunda presenta un token ya rotado y la detección de reutilización de INF-07 tumba la sesión
      entera del usuario, correctamente y sin que sea culpa suya.
- [ ] `useAuthStore` con `persist`; recargar la página mantiene la sesión.
- [ ] Un fallo de refresco lleva a la pantalla de inicio de sesión, no a un bucle.

> La tarjeta con más aristas del frontend, y la razón de que F2 vaya pronto: descubrir esto con dos
> pantallas es barato; con quince, no.

### `FE-04` Pantallas de registro e inicio de sesión
**F2** · **M** · **Depende de:** FE-03, CU-01, CU-02
**Toca:** `src/features/auth/`
**Hecho cuando:**
- [ ] Formularios con react-hook-form + Zod, tipos derivados con `z.infer`.
- [ ] La validación de cliente respeta EC-50.3 respecto de la del servidor.
- [ ] Los errores del servidor (correo en uso, credenciales incorrectas) se muestran, no se tragan.
- [ ] Componentes de Base UI, **no ejemplos de shadcn escritos para Radix**: se compone con `render`,
      no con `asChild`.

### `FE-05` Perfil, cambio de contraseña y borrado de cuenta
**F2** · **M** · **Depende de:** FE-04, CU-04, CU-05, CU-06
**Toca:** `src/features/auth/pages/`
**Hecho cuando:**
- [ ] Las tres pantallas funcionando.
- [ ] El borrado de cuenta pide confirmación explícita e irreversible.
- [ ] Tras cambiar la contraseña **no** te echa de la sesión actual.

> **Fin de F2: la aplicación ya es una aplicación.** Buen momento para escribir el primer capítulo
> de la memoria, mientras recuerdas por qué decidiste cada cosa.

---

# ÉPICA 3 — Planos (F3)

### `DOM-01` Validador del plano en `Domain` `[TEST]`
**F3** · **L** · **Depende de:** nada
**Reglas:** las invariantes de `diseño-tfg.md#planos-validacion`
**Toca:** `Tfg.Domain/Layouts/`, `Backend/tests/`
**Hecho cuando:**
- [ ] El plano **se autovalida como objeto de dominio**: no se puede construir uno inválido.
- [ ] Validados los seis tipos de celda (0 vacío, 1 entrada, 2 pasillo, 3 zona de producto, 4 no
      transitable, 5 zona de cobro, 6 baños) y que `products` es obligatorio cuando `id` es 3.
- [ ] `[TEST]` Invariantes cubiertas — **EC-60.1 punto 2**.
- [ ] `[TEST]` Parseo y serialización del JSON del plano — **EC-60.1 punto 3**.

> **Va antes que cualquier manejador de plano, sola.** Si la construyes después, la validación acaba
> repartida entre controlador, manejador y entidad, que es justo el diseño que `stack_tech.md`
> decidió evitar. Y son los únicos tests obligatorios de toda la épica.

### `CU-07` Creación de un plano
**F3** · **M** · **Depende de:** DOM-01, INF-01 (`Layouts`, `UserLayouts`) · `[CU-05]`
**Reglas:** RN-30.1, RN-30.2, RN-30.3
**Toca:** `Application/Layouts/CreateLayout/`
**Hecho cuando:**
- [ ] **Patrón ID First**: la fila se crea con `is_active = FALSE` y se devuelve el `layout_id`
      inmediatamente, para que el frontend pueda autoguardar.
- [ ] El guardado explícito pone `is_active = TRUE`.
- [ ] Autoría registrada según RN-30.1.

### `CU-15` Acceso y visualización de un plano
**F3** · **S** · **Depende de:** CU-07
**Reglas:** RN-30.1
**Toca:** `Application/Layouts/GetLayout/`
**Hecho cuando:**
- [ ] `AsNoTracking` + proyección: es una lectura pura.
- [ ] Comprobado quién puede verlo: propio, importado o publicado.

### `CU-08` Edición de un plano propio
**F3** · **M** · **Depende de:** CU-15
**Reglas:** RN-30.1
**Toca:** `Application/Layouts/UpdateLayout/`
**Hecho cuando:**
- [ ] Solo el autor edita. Un no-autor recibe 403, no 404 silencioso.
- [ ] El JSON pasa por el validador de DOM-01 **antes** de tocar la base de datos.

### `INF-08` Purga de borradores inactivos
**F3** · **M** · **Depende de:** CU-07, INF-06
**Reglas:** RN-30.3
**Toca:** `Infrastructure/BackgroundServices/`
**Hecho cuando:**
- [ ] `BackgroundService` + `PeriodicTimer` borrando planos con `is_active = FALSE` de más de un día.
- [ ] **Abre un `IServiceScope` por ejecución con `IServiceScopeFactory`.** El servicio es singleton
      y el `DbContext` es *scoped*: inyectarlo directamente es una dependencia cautiva, y falla en
      Development porque `ValidateScopes` lo detecta.

> Es la basura que genera el patrón ID First. Va aquí y no «cuando haya tiempo», porque es el primer
> `BackgroundService` del proyecto y el patrón se repite en F7 con el scraping.

### `FE-06` Editor de planos con Gridstack `[DEP]`
**F3** · **L** · **Depende de:** FE-05, CU-07, CU-08
**Toca:** `src/features/layouts/components/editor/`
**Hecho cuando:**
- [ ] Gridstack instalado, **con tu aprobación explícita**.
- [ ] **División de código por ruta** para el editor: es el caso concreto para el que se decidió.
- [ ] El estado del editor vive en `useEditorStore` (Zustand), **no en un Context**: un Context
      re-renderiza a todos los consumidores en cada arrastre.
- [ ] Los atributos `gs-x`, `gs-y`, `gs-w`, `gs-h` mapean a `posx`, `posy`, `width`, `height`.
- [ ] Autoguardado contra el `layout_id` que devolvió CU-07.

### `FE-07` Visor de planos
**F3** · **M** · **Depende de:** FE-06, CU-15
**Toca:** `src/features/layouts/components/viewer/`
**Hecho cuando:**
- [ ] Renderiza en solo lectura, sin cargar el editor.
- [ ] Reutiliza el tipo del plano, no lo redefine.

> **Fin de F3:** dibujas un plano en el navegador, se autoguarda, recargas y sigue ahí.

---

# ÉPICA 4 — POIs y vinculación (F4)

### `INF-09` Puerto de búsqueda de lugares y adaptador de Google Maps `[DEP]`
**F4** · **M** · **Depende de:** INF-01 (`Pois`)
**Toca:** `Application/Common/Interfaces/`, `Infrastructure/Maps/`
**Hecho cuando:**
- [ ] Interfaz declarada en `Application/Common/Interfaces/` — **regla 3 de `file_structure.md`**.
- [ ] Implementación en `Infrastructure`. **El `HttpClient` no entra en el manejador.**
- [ ] Clave de API en user-secrets en desarrollo, variable de entorno en despliegue.
- [ ] Contemplados **los dos caminos**: POI con `Place ID` de Google Maps (preferente) y POI sin
      presencia en Maps, guardado por dirección física.

> Este es el patrón de dependencia externa que repetirás en F7 (scraping) y F10 (IA). Si esta
> primera vez lo haces mal, las otras dos salen igual de mal.

### `CU-10` Vinculación de un plano a un POI
**F4** · **M** · **Depende de:** INF-09, CU-07 · `[CU-05]`
**Reglas:** RN-40.1, RN-30.5
**Toca:** `Application/Layouts/LinkLayoutToPoi/`
**Hecho cuando:**
- [ ] Un plano puede vincularse a **varios** POIs.
- [ ] Se crea el POI si no existía; se reutiliza si sí.

### `CU-11` Publicación de un plano
**F4** · **S** · **Depende de:** CU-10
**Reglas:** RN-30.1, RN-30.5
**Toca:** `Application/Layouts/PublishLayout/`
**Hecho cuando:**
- [ ] Comprobado el requisito de publicación de RN-30.5 (la vinculación previa).
- [ ] Solo el autor publica.

### `CU-16` Listado de planos de un POI
**F4** · **M** · **Depende de:** CU-11 · **⚠ verificación parcial**
**Reglas:** RN-30.2
**Toca:** `Application/Pois/ListPoiLayouts/`
**Hecho cuando:**
- [ ] Devuelve los planos publicados del POI, ordenados por upvotes.
- [ ] **Anotado como verificación PARCIAL** en `registro-de-verificacion.md`: sin CU-17 todos los
      recuentos son 0 y el `ORDER BY` no se ejerce nunca — no distingue ascendente de descendente.
- [ ] Añadida una casilla a la tarjeta CU-17 para cerrar esta verificación.

### `FE-08` Mapa y selección de POI
**F4** · **L** · **Depende de:** FE-07, CU-10, CU-16
**Toca:** `src/features/pointsOfSale/`
**Hecho cuando:**
- [ ] Mapa embebido de Google Maps con selección de punto de venta.
- [ ] Camino alternativo para POIs sin presencia en Maps.
- [ ] La clave del mapa que va al navegador **es una clave restringida por dominio**, no la misma
      que usa el backend.

---

# ÉPICA 5 — Biblioteca y valoración (F5)

### `CU-14` Acceso a [Tu Biblioteca]
**F5** · **M** · **Depende de:** CU-15
**Reglas:** ninguna (no enlaza ninguna RN)
**Toca:** `Application/Library/GetLibrary/`
**Hecho cuando:**
- [ ] Devuelve planos **propios e importados** en una sola vista, distinguibles entre sí.
- [ ] Una sola consulta, no una por plano.

> Va la primera de la épica: hace visible todo lo que viene después.

### `CU-12` Importación de un plano a [Tu Biblioteca]
**F5** · **S** · **Depende de:** CU-14 · `[CU-05]`
**Reglas:** ninguna enlazada — **verifica si falta una RN** sobre qué se puede importar
**Toca:** `Application/Library/ImportLayout/`
**Hecho cuando:**
- [ ] Se crea la fila de `user_layouts`; **el plano no se duplica**.
- [ ] Importar dos veces el mismo plano no crea dos filas.

### `CU-09` Fork de un plano de terceros
**F5** · **M** · **Depende de:** CU-12
**Reglas:** RN-30.4
**Toca:** `Application/Layouts/ForkLayout/`
**Hecho cuando:**
- [ ] El fork **sí** duplica el plano y el nuevo tiene autoría propia. Diferencia clara con CU-12.
- [ ] El original no se altera de ninguna forma.

### `CU-17` Upvote y retirada de upvote
**F5** · **M** · **Depende de:** CU-16 · `[CU-05]`
**Reglas:** RN-40.2, RN-40.3, RN-70.2
**Toca:** `Application/Ratings/ToggleUpvote/`
**Hecho cuando:**
- [ ] El voto es **por par plano-POI**, no por plano. Un mismo plano puede ser preciso para un POI y
      no para otro: es lo que justifica el diseño de la tabla.
- [ ] Un usuario vota una vez por par (RN-40.2).
- [ ] Un usuario **no vota su propio plano** (RN-40.3).
- [ ] Comprobado el efecto del borrado de cuenta sobre los recuentos (RN-70.2), que CU-17 cita
      expresamente en su post-condición.
- [ ] **Cerrada la verificación pendiente de CU-16** con upvotes reales y orden comprobado.

### `CU-13` Borrado de un plano de [Tu Biblioteca]
**F5** · **L** · **Depende de:** CU-09, CU-17
**Reglas:** RN-70.5
**Toca:** `Application/Library/RemoveLayout/`
**Hecho cuando:**
- [ ] La referencia del usuario al plano se borra **siempre**.
- [ ] El plano se borra del sistema **solo si** se cumplen las tres a la vez: quien borra es el
      autor, **y** el plano no está publicado, **y** ningún otro usuario lo tiene en su biblioteca.
- [ ] Probados los cuatro escenarios: autor sin publicar y sin importadores → desaparece; autor con
      el plano publicado → sobrevive; autor con importadores → sobrevive; no-autor → solo pierde su
      referencia.

> **El caso de uso más difícil de los diecisiete, y no lo parece.** Tres condiciones simultáneas,
> tres formas de equivocarse en silencio, y el fallo se manifiesta como «desapareció un plano de la
> biblioteca de otra persona». Por eso va el último de la épica.

### `FE-09` Pantalla de [Tu Biblioteca]
**F5** · **M** · **Depende de:** FE-08, CU-14, CU-12, CU-13
**Toca:** `src/features/layouts/pages/`

### `FE-10` Ficha de POI con listado y upvote
**F5** · **M** · **Depende de:** FE-09, CU-16, CU-17
**Toca:** `src/features/pointsOfSale/pages/`

---

> ## ◆ HITO: CU-01 … CU-17 completos
>
> Todo lo especificado en `especificacion-funcional.md` está implementado y verificado. **A partir
> de aquí, todo lo que añadas es mejora, no requisito.** Es el punto de corte del roadmap: si en
> marzo hay que recortar, se recorta de aquí para abajo y en el orden inverso al que aparece.
>
> Momento de actualizar `CLAUDE.md`, que hoy describe un backend «sin manejadores, sin
> controladores».

---

# ÉPICA 6 — Listas de la compra (F6) `[SIN CU]`

### `ESP-01` Escribir los casos de uso y la decena RN-50 `[ESP]`
**F6** · **L** · **Depende de:** hito · **BLOQUEA TODA LA ÉPICA**
**Toca:** `docs/especificacion-funcional.md`, `docs/logica-de-negocio.md`
**Hecho cuando:**
- [ ] Escritos CU-18* a CU-21* con el formato de la `## Plantilla` que ya tienen ambos documentos.
- [ ] Escrita la decena **RN-50**, que hoy está libre, con la trazabilidad en ambas direcciones.
- [ ] Especificado el comportamiento de *checklist*: marcar un producto **no lo borra**, lo mueve a
      la lista consecutiva; desmarcarlo lo devuelve.
- [ ] **Subida a regla la definición de «comprado»**: hoy está en `diseño-tfg.md` §recomendador
      («cuando un producto aparece en una lista y luego se marca, una vez por lista»), que es un
      documento exploratorio. F9 depende de esa regla.
- [ ] Escrita la vinculación lista ↔ plano, que F11 necesita.

> **EC-80.2**: sin esto, implementar sería inventarse reglas de negocio. Y la última casilla es la
> que más adelante evita rehacer el recomendador.

### `CU-18*` Crear una lista de la compra
**F6** · **S** · **Depende de:** ESP-01 · `[CU-05]`
### `CU-19*` Acceder y modificar una lista (checklist)
**F6** · **L** · **Depende de:** CU-18*
**Hecho cuando:**
- [ ] Añadir, borrar, modificar, marcar y desmarcar productos.
- [ ] Marcar **mueve**, no borra.
- [ ] Registrado el contador de «comprado» que F9 va a consumir.
### `CU-20*` Borrar una lista de la compra
**F6** · **M** · **Depende de:** CU-19*
**Reglas:** RN-70.3 (ya escrita: desactivación, no borrado inmediato)
### `CU-21*` Vincular una lista a un plano
**F6** · **M** · **Depende de:** CU-19*, CU-14
> Requisito previo de F11. Tiene valor por sí sola aunque la ruta se recorte.
### `FE-11` Pantalla de listas de la compra
**F6** · **L** · **Depende de:** FE-10, CU-19*

---

# ÉPICA 7 — Catálogo y scraping (F7) `[SIN CU]`

La épica más larga e incierta. **Requisito duro del anteproyecto: al menos dos catálogos.**

### `ESP-02` Escribir los CU de suscripción y la decena RN-60 `[ESP]`
**F7** · **M** · **BLOQUEA LA ÉPICA** · **Depende de:** ESP-01
- [ ] CU-22* ver sitios compatibles, CU-23* suscribirse, CU-24* desuscribirse.
- [ ] Decena **RN-60**, libre a día de hoy.
- [ ] Especificado el emparejamiento por atributos: qué significa exactamente que un atributo
      **restrictivo** nunca se relaja y uno **relajable** sí.

### `CU-22*` Ver puntos de venta compatibles
**F7** · **S** · **Depende de:** ESP-02
### `CU-23*` Suscribirse a un punto de venta
**F7** · **S** · **Depende de:** CU-22* · `[CU-05]`
> Escribe en `user_sites`. Primera tabla de usuario desde F6: revisa CU-05.
### `CU-24*` Desuscribirse
**F7** · **S** · **Depende de:** CU-23*
### `FE-12` Pantalla de suscripciones
**F7** · **M** · **Depende de:** FE-11, CU-22*, CU-23*, CU-24*

### `SCR-01` Puerto de scraping y AngleSharp `[DEP]`
**F7** · **M** · **Depende de:** ESP-02
- [ ] AngleSharp instalado **con aprobación explícita**.
- [ ] `ISiteScraper` en `Application/Common/Interfaces/`, adaptadores en `Infrastructure/Scraping/`.
- [ ] Mismo patrón que INF-09. Si aquello salió bien, esto es mecánico.

### `SCR-02` Primer scraper real, de un solo sitio
**F7** · **L** · **Depende de:** SCR-01
- [ ] Extrae nombre crudo y precio, y **guarda el nombre crudo intacto** en `site_products`.
- [ ] Se invoca **a mano**, todavía no periódicamente.
- [ ] Documentado el ritmo de peticiones y el respeto al sitio de origen.

### `SCR-03` ► Redactar el catálogo completo
**F7** · **L** · **Depende de:** SCR-02
- [ ] Conceptos (`catalog_items`), términos (`catalog_terms`) y sinónimos redactados **a partir de
      los nombres reales** obtenidos en SCR-02.
- [ ] Ampliado el `CatalogSeeder`, que hoy solo carga un catálogo inicial pequeño.

> **El paso más contraintuitivo del roadmap.** Va después del scraper a propósito: `CLAUDE.md` ya lo
> decidía así. Un catálogo redactado sin ver datos reales es una lista de deseos que se tira entera.

### `SCR-04` Emparejador oferta ↔ término del catálogo
**F7** · **L** · **Depende de:** SCR-03
- [ ] Usa `pg_trgm`, que la migración `AddCatalogAndPricing` ya habilitó.
- [ ] **Un atributo restrictivo (`lactosa`, `gluten`) nunca se relaja.** Un relajable (`grasa`,
      `tratamiento`) sí, a cambio de precio.
- [ ] Probado con casos reales del scrape, no con ejemplos inventados.

> El punto más difícil intelectualmente de todo el TFG, más que la ruta. Equivocarse aquí no da un
> error: da una recomendación que envenena a alguien intolerante a la lactosa. Trátalo en
> consecuencia.

### `SCR-05` Segundo scraper
**F7** · **L** · **Depende de:** SCR-04
- [ ] Segundo sitio funcionando: cierra el requisito del anteproyecto.
- [ ] Confirmado que **no hay identidad de producto entre sitios**: dos ofertas de dos cadenas nunca
      son «el mismo producto».

### `SCR-06` Ejecución periódica en segundo plano
**F7** · **M** · **Depende de:** SCR-05, INF-08
- [ ] `BackgroundService` + `PeriodicTimer`, con `IServiceScopeFactory` por ejecución.
- [ ] Un fallo de un sitio **no tumba** el servicio ni impide scrapear los demás.

> Va el último: un `BackgroundService` que se ejecuta solo es una pesadilla para depurar. Primero
> haz que funcione cuando lo llamas tú.

---

# ÉPICA 8 — Escaneo de precios (F8) `[SIN CU]`

La mejor relación resultado/esfuerzo del proyecto, y lo que mejor se ve en una demostración.

### `ESP-03` Escribir CU-25* y CU-26* `[ESP]` — **M**, depende de ESP-02
### `CU-25*` Escanear precios de una lista
**F8** · **L** · **Depende de:** ESP-03, CU-19*, SCR-04, CU-23*
- [ ] Cruza los productos de la lista con los precios de **los sitios suscritos por el usuario**.
- [ ] Muestra el precio más barato por producto y quién lo ofrece.
- [ ] Un producto sin emparejar se muestra como tal; no desaparece en silencio.
### `CU-26*` Generar listas derivadas por sitio
**F8** · **M** · **Depende de:** CU-25* · `[CU-05]`
- [ ] `Mi lista (Gadis)`, `Mi lista (Carrefour)` con los productos más baratos de cada uno.
### `FE-13` Pantalla comparativa de precios
**F8** · **L** · **Depende de:** FE-12, CU-25*, CU-26*

---

# ÉPICA 9 — Recomendador por co-ocurrencia (F9) `[SIN CU]`

### `REC-01` Decidir de dónde salen los datos
**F9** · **M** · **Depende de:** CU-19* · **hazlo ANTES de implementar**
- [ ] Elegido: sembrar listas sintéticas en Development y **declararlo en la memoria**, o preparar un
      conjunto de datos y **documentar la limitación**.

> Un recomendador por co-ocurrencia con cinco listas devuelve ruido o vacío. Lo que no es una salida
> es enseñar una pantalla vacía y decir que «funcionaría con más usuarios».

### `REC-02` Consulta de co-ocurrencia
**F9** · **L** · **Depende de:** REC-01
- [ ] Vive en `Persistence/Queries/` detrás de un puerto propio, **no en `IAppDbContext`**: es el
      único sitio del proyecto donde se justifica salirse, y está desarrollado en
      [`05-estructura-y-clases.md`](./05-estructura-y-clases.md) §4-E.
- [ ] Opera sobre **conceptos** (`catalog_items`), que es la granularidad decidida — no sobre
      términos ni sobre ofertas.
- [ ] Comprobado que **no evalúa en cliente**: mira el SQL generado.

### `ESP-04` + `CU-27*` Recomendación de productos — **M** · **FE-14** Pantalla — **M**

---

# ÉPICA 10 — Recetas por IA (F10) `[SIN CU]` `[SIN DISEÑO DE DATOS]`

### `ESP-05` Diseñar la persistencia de recetas `[ESP]`
**F10** · **M** · **BLOQUEA LA ÉPICA**
- [ ] Cierra el TO-DO de `arquitectura-de-datos.md`: ¿se persisten o son efímeras? ¿se cachean por
      conjunto de productos? ¿cuentan como dato personal a efectos de RN-70?
- [ ] Migración, si la respuesta exige tabla.

### `AI-01` Puerto y adaptador de IA `[DEP]`
**F10** · **M** · **Depende de:** ESP-05
- [ ] **La clave de la API vive en el backend.** Jamás en una variable `VITE_`: todo lo que lleva ese
      prefijo se sustituye textualmente en el paquete que va al navegador y es público
      ([`07-configuracion-frontend.md`](./07-configuracion-frontend.md) §7).
- [ ] Timeout y comportamiento ante fallo del proveedor definidos: la pantalla degrada, no se cuelga.

### `CU-28*` Sugerir recetas — **M** · **FE-15** Pantalla — **S**

---

# ÉPICA 11 — Ruta sobre el plano (F11) `[SIN CU]` `[SIN DISEÑO DE DATOS]`

La épica de mayor riesgo y la primera candidata a recortar.

### `SPK-01` Tanteo plano → grafo `[SPIKE]`
**⚠ hacer durante F3, no aquí** · **S**
- [ ] Convertido **un** plano de ejemplo en un grafo y comprobado si el resultado tiene sentido.
- [ ] Respondido: ¿nodo por celda o nodo por zona?
- [ ] Código **desechable**: sin tests, sin integrar, no entra en `main`.

> El objetivo no es tener la ruta. Es saber, cinco meses antes de la entrega, si esto es viable.

### `ESP-06` Diseñar el modelo de grafo y el algoritmo `[ESP]`
**F11** · **L** · **BLOQUEA LA ÉPICA** · **Depende de:** SPK-01
- [ ] Definido qué es un nodo y cómo se conectan las zonas de producto (`id: 3`) con los pasillos
      (`id: 2`) adyacentes.
- [ ] **Decidido y justificado por escrito**: ¿camino mínimo con paradas obligatorias (un viajante
      de comercio con pocas paradas) o recorrido codicioso «al siguiente más cercano»?

> Esa última casilla decide si la épica dura una semana o un mes. **El recorrido codicioso es
> perfectamente defendible en un TFG** si lo declaras como decisión consciente y explicas la
> alternativa. Lo indefendible es intentar el óptimo, no llegar y no contarlo.

### `RUT-01` Conversión plano → grafo `[TEST]`
**F11** · **L** · **Depende de:** ESP-06
- [ ] Vive en `Domain`: es lógica pura sin dependencias.
- [ ] `[TEST]` Un plano con zonas aisladas se detecta como tal en vez de producir un grafo imposible.

### `CU-29*` Mostrar ubicación de los productos — **M** · **CU-30*** Enrutar la compra — **L** · **FE-16** Visualización — **L**

---

# ÉPICA 12 — Cierre (F12)

### `DEP-01` Servir la SPA desde el backend
**F12** · **M**
- [ ] `.targets` que copia `tfgweb/dist/` al `wwwroot` en el `publish` — esqueleto en
      [`06-configuracion-backend.md`](./06-configuracion-backend.md) §4.3.
- [ ] `app.MapFallbackToFile("index.html")` **después** de `MapControllers()`. Al revés, la SPA se
      come las rutas de la API.
- [ ] Retirados los dos `TODO` comentados de `Program.cs`.

### `DEP-02` Configuración de despliegue
**F12** · **M**
- [ ] Todos los secretos por variable de entorno con `__` como separador.
- [ ] Verificado que **ningún** user-secret es necesario en producción.
- [ ] `app.MapOpenApi()` sigue restringido a Development.

### `MEM-01` Memoria
**Constante, no una fase**
- [ ] Un capítulo al terminar cada fase, mientras recuerdas por qué decidiste cada cosa.
- [ ] `docs/registro-de-verificacion.md` alimenta el capítulo de validación: ya es medio capítulo
      escrito sobre la marcha.
- [ ] `docs/memoria/modelo-tfg-fic-v1.6_2223xun/` **no se edita**: es la plantilla oficial.

---

## Resumen

| Épica                           | Tarjetas | Talla | Estado de la especificación                          |
| ------------------------------- | -------- | ----- | -----------------------------------------------      |
| 0 Andamiaje                     | 8        | M     | —                                                    |
| 1 Cuenta y sesión               | 7        | L     | ✅ CU-01..CU-06 escritos (falta CU del refresco)     |
| 2 Frontend base                 | 5        | L     | —                                                    |
| 3 Planos                        | 6        | L     | ✅ CU-07, CU-08, CU-15                               |
| 4 POIs                          | 5        | L     | ✅ CU-10, CU-11, CU-16                               |
| 5 Biblioteca                    | 7        | L     | ✅ CU-09, CU-12, CU-13, CU-14, CU-17                 |
| **— hito: núcleo defendible —** | **38**   |       |                                                      |
| 6 Listas de la compra           | 6        | L     | ❌ sin CU, sin RN. RN-50 libre                       |
| 7 Catálogo y scraping           | 11       | XL    | ❌ sin CU, sin RN. RN-60 libre                       |
| 8 Escaneo de precios            | 4        | L     | ❌ sin CU                                            |
| 9 Recomendador                  | 5        | L     | ❌ sin CU                                            |
| 10 Recetas por IA               | 4        | M     | ❌ sin CU **y sin diseño de datos**                  |
| 11 Ruta                         | 6        | XL    | ❌ sin CU **y sin diseño de datos**                  |
| 12 Cierre                       | 3        | M     | —                                                    |

**Cinco tarjetas `[ESP]` bloquean sus épicas enteras** (ESP-01 a ESP-06). Ninguna es código y todas
son trabajo real. Si en algún momento el tablero se queda sin nada en «Listo para empezar», casi
seguro que la causa es una de ellas.

**Tres tarjetas añaden dependencias** y necesitan tu aprobación explícita por EC-80.3: FE-01 (el
stack de frontend decidido pero no instalado), FE-06 (Gridstack), SCR-01 (AngleSharp), AI-01 (el
cliente de IA).

**Tres tarjetas llevan tests obligatorios** por EC-60.1, y ninguna otra: INF-04 (formato del token),
DOM-01 (invariantes y JSON del plano) y RUT-01 (el grafo). Fuera de ahí, **EC-60.3**: no añadas
tests por iniciativa propia.
