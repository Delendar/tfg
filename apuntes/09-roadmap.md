# Roadmap de implementación

> Documento 9 de los apuntes. **No es documentación del proyecto**: `docs/` manda. Aquí se propone
> un **orden**, y sobre todo se explica **por qué ese orden y no otro**, que es lo que de verdad se
> aprende. El backlog operativo, tarjeta a tarjeta, está en [`10-backlog.md`](./10-backlog.md).

---

## 0. Antes del orden, los criterios

Un roadmap que sea solo una lista de cosas por hacer no enseña nada y envejece mal. Lo útil es
entender **qué obliga a que A vaya antes que B**. Hay exactamente cinco fuerzas en este proyecto, y
todas las decisiones de orden que verás abajo salen de una de ellas.

### Criterio 1 — Dependencia dura de datos

Si un caso de uso escribe en una tabla que otro necesita leer, el que escribe va primero. Parece
obvio y sin embargo es la fuente del 90 % de los bloqueos reales.

Ejemplo del proyecto: **CU-16** (listar los planos de un POI) ordena por número de upvotes. Si lo
implementas antes que **CU-17** (dar upvote), no puedes probarlo con datos reales: la columna
siempre vale 0 y el `ORDER BY` no se ejerce nunca. Compila, pasa, y la primera vez que hay upvotes
descubres que ordenabas al revés.

### Criterio 2 — Dependencia de especificación

**EC-70.3 dice que el diseño se escribe antes que el código.** Esto no es burocracia: hay
funcionalidades en `diseño-tfg.md` que **no tienen `CU-NN` escrito** —listas de la compra, escaneo
de precios, recomendador, recetas por IA, ruta— y dos que **ni siquiera tienen diseño de datos**
(el propio `arquitectura-de-datos.md` §TO-DO las declara pendientes de planificar).

Para esas, la primera tarea no es programar: es **escribir el caso de uso y las reglas**. Si te
saltas ese paso acabas inventando reglas de negocio sobre la marcha, que es justo lo que **EC-80.2**
prohíbe. En el roadmap estas tareas aparecen marcadas `[ESP]` y son **bloqueantes de su fase
entera**.

### Criterio 3 — Coste de retrabajo

Algunas piezas, si llegan tarde, obligan a reabrir todo lo hecho. La cadena de autenticación es el
caso puro: si escribes ocho controladores y **luego** metes `UseAuthentication()`, tienes que
revisar los ocho para ver cuáles llevan `[Authorize]`, cuáles leen el `sub` del token, y cuáles
asumían un usuario que antes llegaba siempre nulo. Estas piezas van **al principio**, aunque no se
vean en pantalla.

El caso opuesto también existe: hay trabajo que si lo haces pronto lo vas a tirar. Un ejemplo real
es el **catálogo completo de productos**. `CLAUDE.md` ya lo dice —«el catálogo completo se redacta
en el plan 3, **a partir del primer scrape real**»— porque hasta que no ves cómo escriben los
nombres los supermercados de verdad, cualquier catálogo que redactes será una lista de deseos.

### Criterio 4 — Reducción de incertidumbre

En un TFG el riesgo no es el código difícil, es el código **incierto**: aquello de lo que no sabes
todavía si va a funcionar. En este proyecto hay tres focos de incertidumbre, en orden decreciente:

1. **La conversión plano → grafo y el cálculo de ruta.** No tiene diseño, no tiene formato
   intermedio decidido, y es el único punto donde hay un algoritmo no trivial.
2. **El scraping.** Depende de webs de terceros que no controlas y que cambian sin avisar. Dos
   catálogos distintos es un requisito explícito del anteproyecto.
3. **El emparejamiento oferta ↔ término del catálogo.** Es el punto donde el vocabulario del dominio
   (concepto / término / oferta / atributo restrictivo) deja de ser vocabulario y se convierte en
   código que acierta o falla.

La regla clásica de gestión de riesgo dice *ataca lo incierto pronto*. Aquí eso choca de frente con
el criterio 1: no puedes calcular rutas sin planos, ni emparejar ofertas sin catálogo. La solución
no es reordenar las fases, es **hacer un tanteo temprano y desechable** (*spike*) de las dos cosas
más inciertas mientras trabajas en otra fase. Lo verás abajo como `[SPIKE]`.

### Criterio 5 — Demostrabilidad

Cada fase debe terminar en algo que **puedas enseñar y verificar**, y que puedas anotar en
`docs/registro-de-verificacion.md` igual que ya has anotado los tres planes de datos. Una fase que
termina en «ya está la mitad de la capa de aplicación» no es una fase, es una interrupción.

Este criterio es el que justifica meter frontend **pronto** y no al final, aunque técnicamente
podrías hacer toda la API primero. Una API sin pantalla se prueba con Postman y se demuestra
enseñando JSON; en la defensa de un TFG eso vale mucho menos que una pantalla que funciona.

---

## 1. De dónde partes

Conviene ser exacto, porque el punto de partida condiciona la primera fase entera.

| Ya está | Todavía no está |
|---|---|
| Los cuatro proyectos de Clean Architecture compilan sin avisos | Ni un solo manejador de caso de uso |
| Cuatro migraciones: `users`, catálogo + precios + listas, sesiones, planos | Ni un solo controlador |
| 18 entidades POCO con su configuración de API fluida | `IAppDbContext` expone **un** `DbSet`: `Users` |
| `Argon2PasswordHasher` funcionando (RN-SEG-01) | Nada que emita ni valide un JWT |
| `AddProblemDetails()` y `UseExceptionHandler()` en el arranque | Ningún `IExceptionHandler` registrado: el `UseExceptionHandler` no tiene a quién llamar |
| El paquete `JwtBearer` referenciado en `Tfg.Api.csproj` | `UseAuthentication()` **no está en el pipeline**, y `UseAuthorization()` sí |
| El árbol de `features/` del frontend, con `.gitkeep` | `App.tsx` sigue siendo la demo de Vite |
| React, Tailwind v4, Base UI, lucide, CVA instalados | TanStack Query, Zustand, react-hook-form, Zod y Gridstack: decididos, **no instalados** |
| Tres proyectos de test que compilan | Los tres están vacíos |

Dos cosas de esa tabla merecen que las mires dos veces, porque son las que fijan la fase 0:

- **`IAppDbContext` con un solo `DbSet`.** No es un olvido, es coherente: `Application` solo declara
  lo que consume, y hoy no consume nada. Pero significa que **el primer manejador que toque planos
  no compilará** hasta que amplíes la interfaz. No lo amplíes «por si acaso» de golpe: añade cada
  `DbSet` en la tarjeta que lo necesita. Así la interfaz documenta lo que el dominio usa de verdad.
- **`UseAuthorization()` sin `UseAuthentication()`.** Hoy es inocuo porque no hay controladores. En
  cuanto exista el primero con `[Authorize]`, devolverá 401 **siempre**, con token válido y todo, y
  sin ningún mensaje que te oriente. Es el fallo silencioso más caro que tienes ahora mismo
  agazapado en el repositorio.

---

## 2. Las fases

Doce fases. Las tres primeras y la última son obligatorias; entre medias hay un punto de corte
deliberado que explico en §4.

```
   ┌─ F0  Andamiaje transversal ────────────────┐  sin esto no compila nada
   │                                            │
   ├─ F1  Cuenta y sesión (CU-01..CU-06) ───────┤  todo lo demás exige usuario
   │                                            │
   ├─ F2  Frontend base: la app deja de ser demo┤
   │                                            │
   ├─ F3  Planos: dominio + editor (07,08,15) ──┤
   ├─ F4  POIs y vinculación (10, 11, 16) ──────┤   ◄── NÚCLEO DEFENDIBLE
   ├─ F5  Biblioteca y upvote (09,12,13,14,17) ─┘       CU-01..CU-17 completos
   │
   ├─ F6  Listas de la compra          [SIN CU]
   ├─ F7  Catálogo y scraping          [SIN CU]
   ├─ F8  Escaneo de precios           [SIN CU]
   ├─ F9  Recomendador co-ocurrencia   [SIN CU]
   ├─ F10 Recetas por IA               [SIN CU][SIN DISEÑO DE DATOS]
   ├─ F11 Ruta sobre el plano          [SIN CU][SIN DISEÑO DE DATOS]
   │
   └─ F12 Despliegue y memoria
```

---

### F0 — Andamiaje transversal

**Por qué primero:** es puro criterio 3. Todo lo que hay aquí, si llega después, obliga a reabrir
código ya escrito. Ninguna de estas tareas produce una pantalla ni un endpoint de negocio, y esa es
exactamente la razón por la que la tentación de saltárselas es fuerte.

Contiene:

- Ampliar `IAppDbContext` (solo con lo que la fase 1 vaya a consumir).
- Registrar un `IExceptionHandler` que traduzca las excepciones de dominio al formato de error de
  **EC-50.1**. El `UseExceptionHandler()` que ya está en `Program.cs` lo activará solo.
- **La cadena de autenticación completa**: `AddAuthentication().AddJwtBearer(...)` en la fase 1 del
  arranque y `app.UseAuthentication()` en la fase 2, **antes** de `UseAuthorization()`.
- El servicio que emite y firma el JWT, y el que genera los tokens de refresco según **RN-SEG-02**.
- El primer test de integración con `WebApplicationFactory<Program>` — para eso está declarado el
  `public partial class Program;` que ya tienes.
- `TimeProvider` inyectado en vez de `DateTime.UtcNow` disperso. Sin esto no puedes probar caducidad
  de sesiones sin dormir el test.

Y dos tareas que **no son código**:

- **Decidir cómo identifica el servidor «la sesión actual»** (necesario para CU-03 y CU-04, ver
  [`04-sessions-vs-jwt.md`](./04-sessions-vs-jwt.md) §5).
- **Decidir el idioma de los segmentos de URL** (EC-10.3 no lo cubre).

Ambas van en la fase 0 porque son decisiones que, tomadas tarde, invalidan endpoints ya escritos.

**Termina cuando:** `dotnet test` da verde con un test que arranca la API, llama a un endpoint
autenticado sin token y recibe un `401` **con cuerpo `ProblemDetails`**, no un 401 vacío.

---

### F1 — Cuenta y sesión (CU-01 … CU-06)

**Por qué aquí:** criterio 1 en estado puro. Cada una de las otras dieciséis tarjetas de CU empieza
con la pre-condición «el usuario tiene una sesión activa». Sin esto no puedes probar de verdad nada
más.

Orden interno, que **no** es el orden numérico:

```
CU-01 Registro          → crea el usuario. Sin él no hay con quién probar.
CU-02 Inicio de sesión  → primera vez que se escribe en sessions + refresh_tokens
[INF] Endpoint de refresco → RN-20.4. OJO: no tiene CU escrito (ver más abajo)
CU-03 Cierre de sesión  → primera revocación. Necesita la decisión de F0.
CU-06 Ver perfil        → el más simple; sirve para validar [Authorize] de punta a punta
CU-04 Cambio de contraseña → revoca «todas menos esta»: el caso difícil de RN-20.5
CU-05 Borrado de cuenta → el último, y con matiz (abajo)
```

**El endpoint de refresco no tiene caso de uso.** RN-20.4 describe la rotación y la detección de
reutilización, pero no hay un `CU-NN` que la invoque: es una operación del cliente, no del usuario.
Impleméntala igual —sin ella la sesión muere a los 15 minutos— pero **anótalo**: o se le escribe un
CU, o se documenta expresamente por qué no lo tiene. Es el tipo de hueco que un tribunal detecta.

**El matiz de CU-05.** Es el único caso de uso del proyecto que **hay que volver a tocar cada vez
que aparece una tabla nueva con datos del usuario**. RN-70.1 exige anonimizar todo lo que el sistema
necesite conservar; hoy eso son sesiones y planos, mañana serán listas de la compra, suscripciones a
sitios y upvotes. Dos formas de gestionarlo:

- **La ingenua:** implementarlo al final, cuando ya existan todas las tablas. Riesgo: nunca llega el
  «final», y acabas con un borrado de cuenta a medio hacer que es un problema legal, no técnico.
- **La que recomiendo:** implementarlo **ahora**, cubriendo solo las tablas que existen, y añadir a
  cada tarjeta futura que cree una tabla de usuario una casilla explícita: *«revisar CU-05»*. En el
  backlog verás esa casilla repetida en varias tarjetas. Que se repita es intencionado.

**Termina cuando:** puedes registrar, iniciar sesión, refrescar el token, ver tu perfil, cambiar la
contraseña —comprobando que las **otras** sesiones se caen y la actual no— y borrar la cuenta.

---

### F2 — Frontend base

**Por qué aquí y no al final:** criterio 5. Es donde el proyecto deja de ser un montón de tablas y
pasa a ser una aplicación. También hay una razón técnica: el ciclo de refresco de token es la pieza
de frontend con más aristas de todo el proyecto (una petición que caduca, se reintenta con el token
nuevo, y no debe disparar dos refrescos en paralelo). Descubrir eso pronto, con dos pantallas, es
barato; descubrirlo con quince, no.

Contiene la instalación del stack que está **decidido pero no instalado**: TanStack Query, Zustand,
react-hook-form y Zod. **Ojo con EC-80.3**: aunque estén decididos en `stack_tech.md`, instalarlos
es añadir dependencias, y eso lo apruebas tú explícitamente. Va como una tarjeta propia y
bloqueante, no escondido dentro de otra.

Luego: React Router en modo declarativo, el cliente HTTP con el interceptor de refresco,
`useAuthStore` con `persist`, y las pantallas de registro, inicio de sesión, perfil y cambio de
contraseña.

**Termina cuando:** `npm run dev` abre una aplicación en la que te registras, entras, ves tu perfil,
recargas la página y **sigues dentro**.

---

### F3 — Planos: dominio y editor (CU-07, CU-08, CU-15)

**Por qué aquí:** es el corazón del TFG y la única parte con DDD táctico de verdad. También es la
primera vez que aparecen **tests obligatorios**: **EC-60.1** los exige en los invariantes del plano
y en el parseo/serialización del JSON del plano. No son opcionales y no son iniciativa propia.

El orden interno importa mucho:

```
1. El validador del plano en Domain, con sus tests   ← ANTES que cualquier manejador
2. CU-07 Creación (patrón ID First)
3. CU-15 Acceso y visualización
4. CU-08 Edición de un plano propio
```

**El validador va primero, solo, y con tests, antes de escribir un manejador.** Es la pieza que se
autovalida como objeto de dominio, y si la construyes después de los manejadores acabarás con
validación repartida entre el controlador, el manejador y la entidad — que es exactamente el diseño
que `stack_tech.md` decidió evitar.

Aquí también entra el **patrón ID First**: al abrir el editor se crea ya la fila con
`is_active = FALSE` y se devuelve el `layout_id`. Consecuencia que se olvida siempre: eso genera
basura, y hay que escribir el **servicio de purga** de filas inactivas de más de un día. Va en esta
fase, no «cuando haya tiempo», porque es la primera vez que aparece un `BackgroundService` y ahí es
donde toca aprender que es *singleton* y necesita `IServiceScopeFactory` para tocar el `DbContext`.

En frontend: instalar Gridstack (otra aprobación de dependencia) y montar el editor con división de
código por ruta, que es justo el caso para el que se decidió.

**Termina cuando:** dibujas un plano en el navegador, se autoguarda, recargas y sigue ahí.

---

### F4 — POIs y vinculación (CU-10, CU-11, CU-16)

**Por qué después de F3:** un plano sin vincular tiene sentido; una vinculación sin plano, no.

Novedad de la fase: la primera **dependencia externa real**, la API de Google Maps. Se declara como
interfaz en `Application/Common/Interfaces/` y el adaptador vive en `Infrastructure` — la regla 3 de
`file_structure.md`. Hazlo bien aquí, porque este es el patrón que repetirás con el scraping (F7)
y con la IA (F10). Si esta primera vez metes el `HttpClient` dentro del manejador, las otras dos
saldrán igual de mal.

Recuerda el vocabulario: el POI se identifica **preferentemente por el `Place ID` de Google Maps**,
y solo si no existe en Maps se guarda su dirección física. Los dos caminos hay que implementarlos.

**Ojo con CU-16:** ordena por upvotes, que llegan en F5. Impleméntalo, pero **no lo des por
verificado** hasta que F5 permita generar datos reales. Anótalo en el registro de verificación como
verificación parcial: es más honesto y te ahorra un descubrimiento tardío.

---

### F5 — Biblioteca y valoración (CU-09, CU-12, CU-13, CU-14, CU-17)

**Por qué al final del núcleo:** todo lo de aquí opera sobre planos que ya existen y POIs que ya
están vinculados.

Orden interno:

```
CU-14 Acceso a [Tu Biblioteca]   ← la vista; hace visible todo lo demás
CU-12 Importación
CU-09 Fork de un plano de terceros
CU-17 Upvote y retirada de upvote ← cierra la verificación pendiente de CU-16
CU-13 Borrado de la biblioteca    ← el más delicado, va el último
```

**CU-13 es el más difícil de los diecisiete y no lo parece.** RN-70.5 tiene tres condiciones
simultáneas: se borra la referencia del usuario siempre, pero el plano solo desaparece si quien
borra es el autor **y** no está publicado **y** ningún otro usuario lo tiene importado. Tres
condiciones, tres formas de equivocarse en silencio, y el fallo se manifiesta como «desapareció un
plano de la biblioteca de otro». Ponlo el último, cuando ya sepas de memoria cómo se relacionan
`layouts`, `user_layouts` y `poi_layouts`.

**Al terminar F5 tienes CU-01 … CU-17 completos.** Es el hito más importante del roadmap: es el
punto a partir del cual todo lo que añadas es mejora, no requisito. Detalles en §4.

---

### F6 — Listas de la compra `[SIN CU]`

**Bloqueante `[ESP]`:** hay diseño de datos (`shopping_lists`, `shopping_list_items` están migradas)
y hay descripción en `diseño-tfg.md`, pero **no hay ni un `CU-NN` ni una regla `RN` escrita**. La
decena **RN-50 está libre**, lo cual sugiere que estaba reservada para esto.

Antes de programar hay que escribir, como mínimo:

- Los casos de uso: crear, acceder/modificar, borrar, y vincular una lista a un plano.
- Las reglas del comportamiento de *checklist*: qué significa marcar un producto (no se borra, se
  mueve a la lista consecutiva), y qué pasa al desmarcarlo.
- **La regla de cuándo cuenta como «comprado»**, porque de eso depende el recomendador de F9.
  `diseño-tfg.md` §recomendador ya apunta la respuesta —«se valorará como compra cuando un producto
  aparece en una lista y este posteriormente se marca; una vez por lista»— pero eso está en un
  documento de diseño exploratorio, no en `logica-de-negocio.md`. Súbelo a regla.

Y **revisar CU-05**: aparece la primera tabla nueva de datos de usuario desde F1.

---

### F7 — Catálogo y scraping `[SIN CU]`

La fase más larga, la más incierta y la que tiene el requisito más duro del anteproyecto: **al menos
dos catálogos de puntos de venta diferentes**.

Orden interno, y aquí el orden es contraintuitivo:

```
1. [ESP] Escribir los CU de suscripción a sitios + la decena RN-60
2. Los CU de suscripción (ver sitios compatibles / suscribirse / desuscribirse)
3. El puerto ISiteScraper + AngleSharp   ← aprobación de dependencia (EC-80.3)
4. El PRIMER scraper real, de UN sitio
5. ► REDACTAR EL CATÁLOGO COMPLETO, con el scrape ya en la mano
6. El emparejador oferta ↔ término (atributos restrictivos vs relajables)
7. El segundo scraper
8. El BackgroundService + PeriodicTimer que lo ejecuta periódicamente
```

El paso 5 va **después** del 4 a propósito, y es el criterio 3 aplicado al revés: redactar el
catálogo antes de ver datos reales es trabajo que vas a tirar. `CLAUDE.md` ya lo tenía decidido; el
roadmap solo lo hace explícito.

El paso 6 es el más difícil intelectualmente de todo el TFG, más que la ruta. Es donde el
vocabulario del dominio se convierte en código: un atributo **restrictivo** (`lactosa`, `gluten`) es
un filtro duro que nunca se relaja; uno **relajable** (`grasa`, `tratamiento`) sí puede incumplirse
a cambio de precio. Equivocarte aquí no da un error: da una recomendación que envenena a alguien
intolerante a la lactosa. Trátalo con el respeto que merece y pruébalo con casos reales del scrape.

El paso 8 va al final porque un `BackgroundService` que se ejecuta solo es una pesadilla para
depurar. Primero haz que el scraper funcione cuando **tú** lo llamas; automatízalo después.

---

### F8 — Escaneo de precios `[SIN CU]`

Sale casi gratis si F6 y F7 están bien: cruzar los productos de una lista con los precios de los
sitios a los que el usuario está suscrito, y ofrecer generar listas derivadas por sitio
(`Mi lista (Gadis)`, `Mi lista (Carrefour)`).

Es la fase con **mejor relación resultado/esfuerzo de todo el proyecto**, y también la que mejor se
ve en una demostración. Merece la pena cuidarla.

---

### F9 — Recomendador por co-ocurrencia `[SIN CU]`

Aquí aparece el único sitio del proyecto donde **hay que salirse de `IAppDbContext`**: la consulta
de co-ocurrencia es un `self-join` con agregación que EF Core no expresa bien. Va en
`Persistence/Queries/` detrás de un puerto propio, tal y como está explicado en
[`05-estructura-y-clases.md`](./05-estructura-y-clases.md) §4-E. Es el caso que justifica la
excepción de «sin `IRepository<T>` genérico, repositorios específicos solo donde haya consulta
compleja».

**El problema real de esta fase no es la consulta, son los datos.** Un recomendador por
co-ocurrencia con cinco listas de la compra no recomienda nada: devuelve ruido o vacío. Necesitas
volumen. Dos salidas honestas, y conviene elegir **antes** de implementar:

- Sembrar listas sintéticas en Development, y **decirlo** en la memoria.
- Enseñar el algoritmo funcionando sobre un conjunto de datos preparado, y documentar la limitación.

Lo que no es una salida es enseñar una pantalla vacía y decir que «funcionaría con más usuarios».

---

### F10 — Recetas por IA `[SIN CU]` `[SIN DISEÑO DE DATOS]`

`arquitectura-de-datos.md` §TO-DO lo declara literalmente pendiente de planificar. La primera tarea
es de diseño: ¿se persisten las recetas o son efímeras? ¿Se cachean por conjunto de productos?
¿Cuenta como dato personal a efectos de RN-70?

Técnicamente es la fase más corta de todas: un puerto, un adaptador, un manejador y una pantalla.
El patrón es idéntico al de Google Maps en F4 — que es otra razón para haber hecho aquello bien.

**Una advertencia de seguridad que vale por toda la fase:** la clave de la API de IA **jamás** puede
ir en una variable con prefijo `VITE_`. Todo lo que lleva ese prefijo se sustituye textualmente en
el paquete que se envía al navegador y es público. La llamada a la IA la hace el backend, siempre.
Está desarrollado en [`07-configuracion-frontend.md`](./07-configuracion-frontend.md) §7.

---

### F11 — Ruta sobre el plano `[SIN CU]` `[SIN DISEÑO DE DATOS]`

La fase de mayor riesgo y la última en dependencias. Necesita: planos (F3), listas (F6), vinculación
lista↔plano (F6) y zonas de producto pobladas.

El propio `arquitectura-de-datos.md` deja el plan preliminar: *plano Gridstack → JSON → grafo →
ruta*. Faltan las decisiones difíciles, y todas son de diseño, no de código:

- ¿Qué es un nodo del grafo? ¿Cada celda de la cuadrícula, o cada zona?
- ¿Cómo se conectan las zonas de producto (`id: 3`) con los pasillos (`id: 2`) adyacentes?
- ¿La ruta es un camino mínimo con paradas obligatorias — es decir, un viajante de comercio con
  pocas paradas — o basta con un recorrido codicioso «al siguiente producto más cercano»?

Esa última pregunta es la que decide si la fase dura una semana o un mes. **Un recorrido codicioso
es perfectamente defendible en un TFG** siempre que lo declares como decisión consciente y expliques
la alternativa. Lo que no es defendible es intentar el óptimo, no llegar, y no contarlo.

Por eso esta fase merece un `[SPIKE]` temprano: durante F3, cuando el formato del plano esté fresco,
dedica un rato a convertir **un** plano de ejemplo en un grafo y ver si el resultado tiene sentido.
Código desechable, sin tests, sin integrar. El objetivo no es tener la ruta: es saber, cinco meses
antes de la entrega, si esto es viable.

---

### F12 — Despliegue y memoria

- El `.targets` que copia `tfgweb/dist/` al `wwwroot` del backend en el `publish` — el esqueleto
  está en [`06-configuracion-backend.md`](./06-configuracion-backend.md) §4.3.
- `app.MapFallbackToFile("index.html")` **después** de `MapControllers()`, y las variables de
  entorno con `__` como separador en vez de los user-secrets.
- La memoria en LaTeX.

**Sobre la memoria: no es una fase, es una constante.** Está aquí solo porque la lista tiene que
acabar en algo. Escribe el capítulo de cada fase **al terminar esa fase**, cuando aún recuerdas por
qué tomaste cada decisión. `docs/registro-de-verificacion.md` ya es medio capítulo de validación
escrito sobre la marcha; sigue esa costumbre, es buena.

---

## 3. Los tanteos, fuera de fase

Dos trabajos que **no** son una fase y que conviene intercalar. Son código desechable: sin tests,
sin integrar, sin entrar en `main`.

| Tanteo | Cuándo | Pregunta que responde | Cuánto |
|---|---|---|---|
| `[SPIKE]` Plano → grafo | Durante F3 | ¿Es viable la ruta, y con qué modelo de nodo? | 1–2 días |
| `[SPIKE]` Un scrape a mano | Durante F5 | ¿Cómo son de verdad los nombres de producto? ¿Qué HTML hay? ¿Hay bloqueo? | 1 día |

El segundo tiene un efecto colateral valioso: el resultado es exactamente el insumo que F7 §5
necesita para redactar el catálogo. Un día de tanteo en F5 te ahorra rehacer el catálogo en F7.

---

## 4. El punto de corte

**Al terminar F5 tienes un TFG completo y defendible.** Objetivo cumplido en su núcleo: planos
colaborativos de distribución de supermercados, con biblioteca, vinculación a puntos de venta
reales y valoración por par plano-POI. Diecisiete casos de uso especificados y **verificados**.

Todo lo que viene después —F6 a F11— es lo que hace el proyecto **ambicioso**, y también lo que
tiene diseño incompleto. Conviene tenerlo claro por adelantado, porque llegado marzo la pregunta no
será *qué implemento* sino *qué recorto*, y esa decisión se toma mejor ahora, en frío.

Si hay que recortar, este es el orden en que yo dejaría caer las fases, de la primera que sacrificar
a la última:

1. **F11 (ruta).** La más cara, la más incierta y la más fácil de presentar como línea de trabajo
   futura bien argumentada. Sacrificarla no deja huecos: la vinculación lista↔plano de F6 sigue
   teniendo sentido por sí sola.
2. **F10 (recetas por IA).** Barata pero prescindible; es un adorno sobre las listas.
3. **F9 (recomendador).** Duele más, porque `diseño-tfg.md` le dedica una sección entera de
   análisis de alternativas. Aun sacrificando la implementación, **ese análisis ya es contenido de
   memoria**: has comparado cinco enfoques y justificado la elección. Eso vale.
4. **F8 (escaneo de precios).** A partir de aquí ya duele de verdad: es la mitad del título del
   proyecto.
5. **F7 y F6.** No se recortan. Sin listas de la compra el proyecto no es lo que dice el
   anteproyecto.

Dicho de otra manera: **F0–F5 es el proyecto, F6–F8 es el proyecto completo, F9–F11 es el proyecto
brillante.** Ordena tu esfuerzo sabiendo en cuál de los tres estás.

---

## 5. Errores de secuencia que vas a estar tentado de cometer

Los cinco son reales y los cinco son cómodos en el momento.

**1. «Escribo todos los controladores primero, y luego los relleno.»** Un controlador vacío no se
puede probar y no revela nada. Los descubrimientos —que falta un campo, que el error no encaja en el
formato de EC-50.1— aparecen al implementar el manejador, no al declarar la ruta. Cierra cada CU de
punta a punta antes de empezar el siguiente.

**2. «Amplío `IAppDbContext` con los 18 `DbSet` de golpe.»** Es un minuto de trabajo y arruina la
única señal de acoplamiento que tienes. Esa interfaz es un **inventario de lo que la lógica de
negocio toca de verdad**; si la rellenas entera, deja de decir nada. Añade el `DbSet` en la tarjeta
que lo necesita.

**3. «El frontend al final, cuando la API esté cerrada.»** La API no se cierra nunca hasta que algo
la consume. Cada fase que pasa sin cliente acumula decisiones de forma de respuesta que nadie ha
puesto a prueba, y todas se pagan juntas.

**4. «Los tests del plano después, que ahora corro.»** El validador del plano es uno de los tres
sitios donde **EC-60.1 los hace obligatorios**, y no por capricho: un plano que valida cuando no
debería no falla en el momento — falla tres fases después, dentro del cálculo de ruta, con un grafo
imposible y sin ninguna pista de dónde viene. Se escriben con el validador o no se escriben.

**5. «Empiezo por el scraping, que es lo más divertido.»** Es lo más incierto y lo más autónomo, y
por eso es tan tentador. Pero un scraper sin catálogo produce filas que no se pueden emparejar con
nada, y un catálogo redactado sin scrape es una lista de deseos. Si te pica, canaliza el picor por
el `[SPIKE]` de F5: un día, código desechable, y sigues en el orden.

---

## Preguntas de autocomprobación

<details>
<summary><b>1.</b> ¿Por qué CU-16 se implementa en F4 pero no se puede dar por verificado hasta F5?</summary>

Porque CU-16 lista los planos de un POI **ordenados por número de upvotes**, y los upvotes no
existen hasta CU-17, que está en F5. Puedes implementarlo y comprobar que devuelve los planos
correctos, pero la cláusula de ordenación se ejerce siempre con ceros: no distingue un `ORDER BY`
ascendente de uno descendente. Anótalo como verificación parcial en
`docs/registro-de-verificacion.md` y ciérralo al terminar F5.

Es el patrón general del criterio 1: cuando A lee lo que B escribe y B va después, A se implementa
pero no se verifica.
</details>

<details>
<summary><b>2.</b> ¿Por qué el catálogo completo de productos se redacta *después* del primer scraper y no antes, si es un dato de entrada?</summary>

Porque el catálogo no es un dato de entrada: es un **modelo de los nombres reales que usan los
supermercados**. Los términos del catálogo son el léxico del emparejador de scraping. Si los
redactas imaginando cómo se llaman los productos, produces un vocabulario que no se parece al que
vas a encontrar y tienes que rehacerlo entero en cuanto veas el primer HTML.

Es el criterio 3 en su forma menos intuitiva: no todo el trabajo temprano ahorra retrabajo — el
trabajo temprano **basado en suposiciones** lo genera. `CLAUDE.md` ya lo tenía resuelto al aplazar
el catálogo al plan 3.
</details>

<details>
<summary><b>3.</b> CU-05 (borrado de cuenta) se implementa en F1, pero el roadmap dice que hay que volver a tocarlo varias veces. ¿Por qué no dejarlo directamente para el final?</summary>

Porque «el final» no llega. RN-70.1 y RN-70.2 no son una funcionalidad más: son una obligación sobre
datos personales, y un borrado de cuenta a medio implementar es un problema legal, no una tarjeta
pendiente.

La alternativa es implementarlo pronto **sobre las tablas que existen** y tratar cada tabla nueva de
datos de usuario como un cambio a CU-05, con una casilla explícita en la tarjeta que la crea. Sale
más trabajo repartido, pero en todo momento el borrado de cuenta es correcto **para el sistema tal
como está**, que es lo que exige la regla. Y si hay que recortar fases, no arrastras deuda legal.
</details>

<details>
<summary><b>4.</b> El scraping es el trabajo más incierto del proyecto y la gestión de riesgo clásica dice que lo incierto va primero. ¿Por qué está en F7?</summary>

Porque «atacar lo incierto pronto» choca con la dependencia dura de datos, y la dependencia dura
gana: sin catálogo no hay con qué emparejar lo que scrapees, y sin usuarios ni suscripciones no hay
a quién servirle los precios.

Lo que sí se puede adelantar es **la información**, no la implementación. Ese es exactamente el
papel del `[SPIKE]` de F5: un día de trabajo desechable que responde «¿cómo es el HTML?, ¿cómo
escriben los nombres?, ¿me bloquean?». Reduces la incertidumbre sin construir sobre cimientos que
todavía no existen.

Regla general: cuando el riesgo está atrapado detrás de una dependencia, se adelanta el
**aprendizaje**, no la fase.
</details>

<details>
<summary><b>5.</b> ¿Por qué la decisión sobre «cómo identifica el servidor la sesión actual» está en F0 y no en F1, que es donde se usa?</summary>

Porque condiciona el **contrato de la API**, no solo la implementación de CU-03. Si se resuelve con
un `sid` dentro del JWT, cambia lo que emite el servicio de tokens —que se escribe en F0— y lo que
lee cualquier endpoint futuro. Si se resuelve haciendo que el cliente envíe el secreto del token de
refresco, cambia la forma del cuerpo de varias peticiones y hay que contrastarlo con EC-40.7.

Tomada en F1, ya has escrito el emisor de tokens y probablemente el endpoint de refresco; cambiarla
significa rehacer ambos y los tests que los cubran. Es el criterio 3: **las decisiones que fijan un
contrato van antes que el código que lo implementa**, aunque el motivo para tomarlas aparezca
después.
</details>
