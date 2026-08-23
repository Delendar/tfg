# Especificación: catálogo normalizado de productos y escaneo de precios

Fecha: 2026-08-22
Estado: **diseñado, sin implementar**. Reemplaza el diseño de las secciones «Normalización de
productos» y «Almacenamiento de precios» de
[docs/arquitectura-de-datos.md](/docs/arquitectura-de-datos.md), que quedan obsoletas cuando esto
se implemente.

## Objetivo

Permitir que un usuario escriba una lista de la compra en lenguaje natural («leche sin lactosa»,
«yogur griego», «zanahorias»), ejecute un **escaneo de precios** sobre los puntos de venta a los
que está suscrito, y reciba por cada ítem el producto más barato y el punto de venta que lo vende,
lo más ajustado posible a lo que pidió.

### El problema del diseño anterior

`catalog_items` es hoy una sola tabla con `item_id` y `name`. Modela «Leche», pero no «Leche
entera», «Leche sin lactosa» ni «Leche UHT», y la tabla de precios guarda `item_name` e
`item_brand` como texto suelto en la fila del precio. Consecuencias:

1. El mismo producto escrito de dos formas en dos pasadas de scraping son dos productos distintos.
2. No se puede filtrar por «desnatada» sin recurrir a `LIKE '%desnatada%'`.
3. No hay forma de expresar que «sin lactosa» es una exigencia y «desnatada» una preferencia.

## Decisiones tomadas

| Decisión | Elección | Motivo |
|---|---|---|
| Representación de las variantes | Concepto + atributos en `JSONB`, no árbol de ítems ni EAV | Un SKU con dos atributos se encuentra por cualquiera de los dos; sin explosión combinatoria del catálogo |
| Degradación de la búsqueda | Los atributos **restrictivos** son filtro duro y nunca se relajan | Ofrecer leche normal a quien pidió sin lactosa es un resultado incorrecto, no uno peor |
| Origen del catálogo | Semilla curada a mano, redactada a partir de un primer scrape real | Realismo del corpus sin el riesgo de la agrupación automática |
| Identidad del producto entre sitios | **No se modela** | La funcionalidad no la necesita y es la parte cara del proyecto |
| Historial de precios | `prices` en modo *append-only*, solo cuando el precio cambia | Resuelve la sección «Dudas» de `arquitectura-de-datos.md` a favor de insertar |
| Precio vigente | Desnormalizado en `site_products` | El camino de lectura no toca el histórico |
| Criterio de «más barato» | `price_per_unit` cuando se conoce; `price` cuando no | Sin ello un pack de 6 parece más caro que un brik suelto |
| Categorías de producto | **No se modelan** | Ninguna funcionalidad navega el catálogo por jerarquía (YAGNI) |

### Alternativas descartadas

- **Árbol de ítems** (`catalog_items.parent_id`, con «Leche sin lactosa» como hija de «Leche»).
  Conceptualmente lo más simple, y la cascada sería subir por `parent_id`. Descartado porque el
  nodo es un cubo y un SKU solo cabe en uno: «Leche Kaiku sin lactosa desnatada» tendría que
  archivarse en «Leche sin lactosa» o en «Leche desnatada», y quien pidiese la otra no la
  encontraría nunca. Cubrirlo exige un nodo por combinación.
- **EAV** (`attributes` + `attribute_values` + `product_attribute`), el modelo de Magento y
  PrestaShop. Máxima flexibilidad, pero filtrar por dos atributos son dos *self-joins* y no hay
  tipado. `JSONB` con índice GIN da lo mismo con una tabla y una consulta.
- **Columnas por categoría** (una tabla `milk_products`, otra `yogurt_products`). No escala en un
  catálogo abierto.
- **Híbrido árbol + atributos.** Es lo que tendría un producto comercial maduro, y permitiría
  navegar el catálogo por jerarquía además de filtrar. Descartado por plazo: son dos modelos
  pagados para usar uno y medio.
- **Sin catálogo propio, con búsqueda de texto completo sobre los nombres crudos scrapeados.**
  Resolvería el escaneo de precios sin curación manual, pero mata el recomendador por
  co-ocurrencia: sin clave normalizada, «leche sin lactosa», «Leche s/lactosa» y «leche
  sinlactosa» son tres productos y la matriz no converge.
- **Catálogo derivado automáticamente del scraping** (agrupación de nombres crudos por trigramas).
  Es lo que haría un sistema real y podría ser una aportación propia, pero es un mini-proyecto de
  *entity resolution* con riesgo de no converger dentro del plazo.
- **Taxonomía externa importada** (categorías en español de Open Food Facts, taxonomía de productos
  de Google). Miles de nodos y jerarquía gratis, pero ruidosas, con traducciones irregulares y no
  pensadas para listas de la compra.

### Restricción de plazo

La misma que atraviesa `CODING_STANDARDS.md`. Se traduce aquí en tres recortes explícitos: sin
producto canónico entre sitios, sin tabla de categorías, y sin moderación de emparejamientos.

## Por qué el catálogo normalizado es imprescindible

El argumento no es el buscador de precios: ese podría resolverse con búsqueda difusa sobre los
nombres crudos. El argumento es el **recomendador por co-ocurrencia**, que necesita una clave
estable para que la matriz converja. El desplegable de autocompletado al añadir un ítem a la lista
—el patrón de Bring! o Listonic: *type-ahead* contra un catálogo canónico con el texto libre como
último recurso— no es una comodidad de interfaz, es lo que sostiene una de las tres funcionalidades
grandes del TFG.

Por eso la lista de la compra guarda una referencia al catálogo, y el texto libre queda como vía de
escape que no participa ni en el escaneo ni en el recomendador.

## Modelo de datos

Nueve tablas: seis nuevas, dos modificadas, una ya diseñada que no cambia. Nomenclatura según la
convención ya vigente: tablas en plural, PK `<entidad>_id`, `snake_case` generado por
`EFCore.NamingConventions` (EC-20.12).

### `catalog_items` *(modificada: misma forma, distinto significado)*

Los **conceptos**, en torno a 150 filas. Es la clave del recomendador por co-ocurrencia.

| Columna | Tipo | Constraints |
|---|---|---|
| `item_id` | SERIAL | PK |
| `name` | varchar(100) | NOT NULL, UNIQUE — «Leche» |

### `catalog_terms` *(nueva)*

Lo que ve el usuario en el desplegable, y a la vez el léxico del emparejador. Cada concepto tiene
al menos un término «desnudo» (label «Leche», `attributes` vacío), de modo que el autocompletado
consulta una sola tabla.

| Columna | Tipo | Constraints |
|---|---|---|
| `term_id` | SERIAL | PK |
| `item_id` | integer | NOT NULL, FK `catalog_items` |
| `label` | varchar(120) | NOT NULL, UNIQUE — «Leche sin lactosa» |
| `attributes` | JSONB | NOT NULL DEFAULT `'{}'` — `{"lactosa":"sin"}` |

Índices: `item_id`; y GIN con `gin_trgm_ops` sobre `label` para un autocompletado tolerante a
erratas. Requiere la extensión `pg_trgm`.

### `catalog_term_synonyms` *(nueva)*

Las variantes de escritura reales del corpus: `s/lactosa`, `desnat.`, `0% m.g.`, plurales. Absorbe
la suciedad de los catálogos sin ensuciar los `label` del desplegable.

| Columna | Tipo | Constraints |
|---|---|---|
| `synonym` | varchar(120) | PK |
| `term_id` | integer | NOT NULL, FK `catalog_terms` |

### `product_attributes` *(nueva)*

El vocabulario de atributos, cuatro filas, cargado por el mismo *seeder*. Es lo que hace cumplir la
decisión sobre atributos restrictivos.

| Columna | Tipo | Constraints |
|---|---|---|
| `attribute_key` | varchar(30) | PK |
| `is_restrictive` | bool | NOT NULL DEFAULT FALSE |

Valores iniciales: `lactosa` y `gluten` restrictivos; `grasa` y `tratamiento` relajables.

Dos claves consideradas y descartadas: `formato` (brik contra botella), porque es ruido para elegir
el más barato y cada valor del léxico es curación manual que se paga; y `marca`, porque la marca ya
viaja en su propia columna de `site_products` para mostrarla, y meterla además como atributo
obligaría a mantener las dos sincronizadas para una preferencia que ninguna funcionalidad pide.

### `shopping_list_item` *(modificada)*

La clave primaria actual `(list_id, item_id)` deja de valer: un usuario querrá poner «leche sin
lactosa» y «leche entera» en la misma lista, y son el mismo `item_id`. Pasa a clave subrogada.

| Columna | Tipo | Constraints |
|---|---|---|
| `list_item_id` | SERIAL | PK |
| `list_id` | integer | NOT NULL, FK `shopping_list` |
| `term_id` | integer | FK `catalog_terms` ON DELETE RESTRICT, NULL |
| `custom_name` | varchar(100) | NULL |
| `quantity` | smallint | NOT NULL DEFAULT 1 |
| `is_bought` | bool | NOT NULL DEFAULT FALSE — el usuario lo marcó como comprado |

`term_id` nulo con `custom_name` relleno es la vía de escape para lo que el catálogo no cubra («pan
de la panadería de abajo»): se guarda, se muestra y se marca, pero no se escanea ni alimenta al
recomendador. Un `CHECK` obliga a que exactamente uno de los dos esté presente. El `item_id` del
recomendador se obtiene por *join* con `catalog_terms`, no se duplica aquí.

`ON DELETE RESTRICT` en `term_id` evita que un retoque del *seeder* borre un término que alguien
tiene en su lista.

### `sites`

Sin cambios respecto a lo ya diseñado en `arquitectura-de-datos.md`.

### `user_sites` *(nueva)*

Las suscripciones del usuario a puntos de venta compatibles. Sostiene «suscribirse» y
«desuscribirse», que están en el catálogo de funcionalidades pero no tenían tabla.

| Columna | Tipo | Constraints |
|---|---|---|
| `user_id` | integer | PK, FK `users` |
| `site_id` | integer | PK, FK `sites` |

### `site_products` *(nueva; sustituye la parte de identidad de la tabla de precios anterior)*

La oferta de un sitio, con el dato crudo intacto.

| Columna | Tipo | Constraints |
|---|---|---|
| `site_product_id` | SERIAL | PK |
| `site_id` | integer | NOT NULL, FK `sites` |
| `item_id` | integer | FK `catalog_items`, NULL hasta emparejar |
| `raw_name` | varchar(200) | NOT NULL — literal del catálogo |
| `brand` | varchar(80) | NULL |
| `attributes` | JSONB | NOT NULL DEFAULT `'{}'` — extraídos del `raw_name` |
| `net_content` | numeric(8,3) | NULL |
| `unit` | varchar(5) | NULL — `l`, `ml`, `g`, `kg`, `ud` |
| `gtin` | varchar(14) | NULL |
| `url` | varchar(500) | NULL |
| `external_id` | varchar(100) | NULL — id del producto en el sitio |
| `match_status` | smallint | NOT NULL — 0 pendiente, 1 emparejado |
| `last_seen_at` | timestamptz | NOT NULL |
| `current_price` | numeric(10,2) | NULL |
| `current_price_per_unit` | numeric(10,4) | NULL |

Índices: `(site_id, external_id)` UNIQUE parcial, para reencontrar la fila en cada pasada sin
duplicar; `(item_id) WHERE match_status = 1`, que es por donde entra el escaneo; GIN sobre
`attributes`, declarado con `HasMethod("gin")` en la configuración fluida y no a mano en la
migración, o se pierde en la siguiente regeneración.

`current_price` y `current_price_per_unit` son la desnormalización del precio vigente, que el
scraper actualiza en cada pasada. Sin ella, cada escaneo tendría que buscar el último precio de
cada oferta con un `LATERAL ... ORDER BY scraped_at DESC LIMIT 1`, que es la parte cara de la
consulta.

`gtin` se guarda aunque hoy no se use: es lo que permitiría retomar en el futuro la identidad del
producto entre supermercados.

### `prices` *(nueva)*

Histórico puro, *append-only*. **El camino de lectura no lo toca nunca.**

| Columna | Tipo | Constraints |
|---|---|---|
| `price_id` | SERIAL | PK |
| `site_product_id` | integer | NOT NULL, FK `site_products` |
| `price` | numeric(10,2) | NOT NULL |
| `price_per_unit` | numeric(10,4) | NULL — €/l o €/kg; nulo si no se conoce el formato |
| `scraped_at` | timestamptz | NOT NULL |

Índice `(site_product_id, scraped_at DESC)`.

Se inserta **solo cuando el precio cambia** respecto al último. Así la tabla es una función
escalonada en vez de una copia diaria del catálogo entero: se mantiene pequeña y sigue siendo
histórico completo. La presencia continuada de un producto la registra `last_seen_at`, no `prices`.

## Scraping y emparejamiento

### El mecanismo de emparejamiento

`catalog_terms` no sirve solo para el desplegable: sirve también de léxico del emparejador. Un
término ya es un par (concepto, atributos); si sus palabras aparecen en el nombre crudo, se han
deducido las dos cosas de golpe.

El emparejador no elige *un* término, los **acumula**:

```text
raw_name: "LECHE DESNATADA SIN LACTOSA KAIKU BRIK 1L"
normalizado: [leche, desnatada, sin, lactosa, kaiku, brik, 1l]

términos contenidos:
  «Leche»              {}                      → concepto Leche
  «Leche desnatada»    {"grasa":"desnatada"}
  «Leche sin lactosa»  {"lactosa":"sin"}

resultado: item_id = Leche, attributes = {"grasa":"desnatada","lactosa":"sin"}
```

Un término está «contenido» cuando **todas** sus palabras aparecen en el nombre crudo normalizado
(minúsculas, sin acentos, espacios colapsados), en cualquier posición. Las filas de
`catalog_term_synonyms` cuentan como etiquetas más de su término a estos efectos: `s/lactosa`
contiene igual que «sin lactosa».

El concepto lo fija el término más largo; los atributos son la unión de todos los que coincidan con
ese concepto. Esto evita el fallo por el que se descartó el árbol de ítems: el producto queda
encontrable por cualquiera de sus dos atributos.

Reglas de guarda:

- **Anclaje al inicio.** «Batido de leche» contiene «leche», pero los catálogos escriben el
  sustantivo principal primero («Leche entera Pascual», «Batido de chocolate Puleva»), así que en
  empate gana el término que arranca en la primera palabra. Es una heurística: los falsos positivos
  que deje quedan documentados como limitación conocida.
- **Conflicto en clave restrictiva → `match_status = 0` (pendiente).** Si el nombre da a la vez
  `lactosa: sin` y `lactosa: con`, no se adivina.
- **Conflicto en clave relajable → se descarta esa clave.** El producto se guarda sin ella y sigue
  siendo encontrable por el concepto.
- **Ningún término encaja → `match_status = 0`.** La fila se guarda igual con su `raw_name`: no se
  pierde nada y queda material para ampliar el catálogo.

Cantidad y formato salen aparte, con una expresión regular estructural
(`\d+([.,]\d+)?\s?(l|ml|cl|g|kg|ud)`), no del léxico. La marca sale del campo propio del sitio
cuando lo publica.

### La pasada de scraping

`BackgroundService` con `PeriodicTimer` (diario), abriendo un *scope* por ejecución con
`IServiceScopeFactory` porque el servicio es *singleton*. Por cada sitio activo, dentro de su
propio `try`: **un sitio que falla no aborta la pasada de los demás**, solo se registra.

Por producto crudo:

1. Se localiza la fila por `(site_id, external_id)` y se actualiza; si no existe, se inserta.
2. Se refresca `last_seen_at`.
3. Se recalculan `current_price` y `current_price_per_unit`.
4. Se inserta en `prices` solo si el precio cambió respecto al último.

Un producto que desaparece del catálogo **no se borra**: se queda con `last_seen_at` viejo, y el
escaneo ignora las ofertas no vistas en los últimos 7 días. Borrar destruiría el histórico de
precios por un fallo temporal del scraper.

El emparejador corre en cada pasada sobre **todas** las filas con `match_status = 0`, no solo sobre
las nuevas. Es lo que hace que ampliar el catálogo tenga efecto retroactivo sin intervención
manual: añades el término «Leche sin lactosa» hoy y las ofertas guardadas ayer se emparejan en la
siguiente pasada.

### Reparto por capas

| Capa | Qué |
|---|---|
| `Tfg.Domain` | `ProductMatcher` — normalización, contención de términos, fusión de atributos, extracción de cantidad. Lógica pura, sin dependencias |
| `Tfg.Application` | Puerto `ISiteScraper` (`Task<IReadOnlyList<RawProduct>> ScrapeAsync(...)`) y el orquestador de la pasada |
| `Tfg.Infrastructure` | `GadisScraper`, `CarrefourScraper` con AngleSharp; el `BackgroundService`; `HttpClient` vía `IHttpClientFactory` |

Añadir un supermercado nuevo es una clase que implementa `ISiteScraper` y una fila en `sites`.

### Scraping responsable

Comprobación de `robots.txt`, `User-Agent` identificativo, retardo de 1-2 s entre peticiones y una
sola pasada diaria. Es un requisito legal y ético, no de buenos modales, y debe aparecer en la
memoria.

## El escaneo de precios

### Entrada y salida

El caso de uso recibe `list_id` y el usuario autenticado, y busca sobre los sitios que el usuario
tiene suscritos en `user_sites`. Sin suscripciones activas no se ejecuta: devuelve error de
negocio, no una lista vacía, porque la acción que le toca al usuario es distinta en cada caso.

Se escanean **solo los ítems pendientes** (`is_bought` = FALSE). Buscar el precio más barato de
algo que el usuario ya ha comprado no le sirve para nada, y en una lista a medio comprar sería la
mayor parte del trabajo.

La salida es, por cada ítem pendiente de la lista, uno de tres estados:

| Estado | Cuándo | Qué lleva |
|---|---|---|
| **Encontrado** | hay oferta que cumple los restrictivos | mejor oferta por sitio, cuál es la más barata, y qué preferencias no se cumplieron |
| **No encontrado** | ningún producto cumple los restrictivos | solo el motivo |
| **No escaneable** | ítem de texto libre (`term_id` nulo) | se muestra tal cual, sin precio |

Que la salida sea la **mejor oferta por cada sitio**, y no solo la ganadora global, no es un extra:
es lo que necesita la funcionalidad ya especificada de generar «Lista(Gadis)» y «Lista(Carrefour)»
con los más baratos de cada uno. Sale de la misma consulta.

### La consulta

**La partición de los atributos en restrictivos y relajables se hace antes, en `Domain`**, no en
SQL: es una regla de negocio y su sitio es la capa que la posee. El manejador carga los términos de
la lista y `product_attributes`, parte los `attributes` de cada término en dos objetos JSON, y pasa
a la consulta un único parámetro con las tuplas `(list_item_id, item_id, restrictivos, relajables)`
que el CTE `items_de_la_lista` despliega. La consulta no consulta `product_attributes`.

Con eso, toda la lista se resuelve en una sola consulta:

```sql
SELECT DISTINCT ON (i.list_item_id, sp.site_id)
       i.list_item_id, sp.site_id, sp.site_product_id, sp.raw_name,
       sp.current_price, sp.current_price_per_unit,
       (SELECT count(*) FROM jsonb_each_text(i.relajables) r
        WHERE sp.attributes ->> r.key = r.value) AS coincidencias
FROM   items_de_la_lista i          -- CTE: term_id → item_id + atributos partidos
JOIN   site_products sp ON sp.item_id = i.item_id
WHERE  sp.match_status  = 1
  AND  sp.site_id       = ANY(@sitios_suscritos)
  AND  sp.last_seen_at  > now() - interval '7 days'
  AND  sp.attributes   @> i.restrictivos
  AND  sp.current_price IS NOT NULL
ORDER BY i.list_item_id, sp.site_id,
         coincidencias DESC,
         sp.current_price_per_unit ASC NULLS LAST,
         sp.current_price ASC;
```

Tres detalles que importan:

- **`@> i.restrictivos` es la decisión sobre atributos restrictivos hecha SQL.** «Sin lactosa» no
  se relaja: si nadie lo cumple, no hay filas y el ítem sale como no encontrado.
- **`coincidencias DESC` es la degradación por coincidencia, y es gradual.** Pides «leche entera
  fresca»: gana la que cumple las dos, si no la que cumple una, si no cualquier leche. No es un
  booleano todo-o-nada ni un bucle de reintentos.
- **`current_price_per_unit ASC NULLS LAST`**: primero las ofertas de las que se conoce el €/l,
  ordenadas entre sí, y solo después las de formato desconocido.

`DISTINCT ON` no lo genera LINQ, así que esto es SQL en crudo: `IPriceScanRepository` declarado en
`Application` e implementado en `Infrastructure` con `Database.SqlQuery<T>` de EF Core. Encaja con
el pragmatismo ya decidido —repositorios específicos solo donde hay consulta compleja— y no añade
dependencias.

### Después del escaneo

La comparativa **no se persiste**: es una proyección de lectura que se recalcula cada vez, así que
no hay tabla de resultados ni caché que invalidar. Lo que sí se persiste es lo que el usuario
decida generar a partir de ella: las listas por punto de venta, que son filas normales en
`shopping_list`.

La respuesta lleva el `last_seen_at` más antiguo de las ofertas usadas, para que la interfaz pueda
decir «precios actualizados el 21 de agosto» en vez de dar a entender que son de ahora mismo.

## Errores y casos límite

### Fallos del scraping

Principio: **ante la duda, no escribir**. Un dato ausente se nota; un precio inventado se propaga a
la comparativa y el usuario se fía de él.

| Situación | Comportamiento |
|---|---|
| Sitio caído, 403, *timeout* | `try` por sitio, se registra (EC-50.2). No se toca ninguna fila. Las ofertas conservan su `last_seen_at`; si el sitio no vuelve en 7 días salen solas del escaneo, y si vuelve antes se recuperan solas |
| Maquetación cambiada, selectores rotos | Si una pasada devuelve menos de la mitad de productos que la anterior para ese sitio, **se descarta entera** y se registra como sospechosa. Sin esta guarda, un rediseño de la web vacía el catálogo |
| Precio no parseable («Desde 1,29 €», «2x1») | La oferta se guarda con `current_price` nulo y queda fuera del escaneo. El parseo va con `CultureInfo("es-ES")` y por `TryParse` (EC-50.5): `"1,29"` con `InvariantCulture` da **129** |
| Producto sin formato declarado | `net_content` nulo → `price_per_unit` nulo → ordena al final por `NULLS LAST`. No es un error, es información parcial |
| Producto repetido en la misma pasada | El *upsert* por `(site_id, external_id)` es idempotente. Si el sitio no publica identificador, la clave es un *hash* estable de `url` + `raw_name` |
| Parada de la aplicación a mitad | `CancellationToken` en toda la pasada y confirmación por lotes de ~100 productos. Cada producto es independiente y el *upsert* es idempotente: la siguiente pasada retoma sin estado que reconciliar |

### Fallos del escaneo

Todos como `ProblemDetails` con código, según EC-50.1:

| Caso | Respuesta |
|---|---|
| La lista no existe **o es de otro usuario** | 404 `ERROR_LIST_NOT_FOUND`. El mismo código en ambos casos: un 403 distinguible revelaría que la lista existe |
| El usuario no tiene suscripciones | 409 `ERROR_NO_SUBSCRIBED_SITES`. La acción que le toca al usuario es suscribirse, y la interfaz necesita poder distinguirlo de una lista vacía |
| Lista sin ítems, o solo con ítems de texto libre | 200 con el resultado correspondiente. No es un fallo |
| Ningún producto cumple los restrictivos | 200, ítem en estado «no encontrado». Es la regla funcionando, no un error |

Concurrencia: si el scraper actualiza `current_price` mientras se ejecuta un escaneo, la
comparativa puede mezclar precios de dos pasadas. MVCC garantiza que cada fila es coherente, y una
diferencia de minutos en precios diarios no cambia ninguna decisión. Blindarlo costaría un
*snapshot* que no compensa.

### Casos límite del catálogo

- **Reemparejado de lo pendiente**: resuelto por el barrido de `match_status = 0` en cada pasada.
- **Cambio de un término ya usado**: si se modifican los atributos de un término existente, las
  ofertas ya emparejadas conservan los viejos. Requiere una acción explícita de reemparejado
  completo del sitio, que queda como operación administrativa poco frecuente. No se monta
  detección automática.
- **Mezcla de dimensiones dentro de un concepto** (yogur vendido por gramos y por unidades): el
  €/kg y el €/ud se comparan como números aunque no lo sean. Es raro dentro de un mismo concepto y
  no justifica complicar el modelo.

### Lo que este diseño deliberadamente no cubre

Debe estar escrito: en la defensa la respuesta buena es «lo consideré y lo dejé fuera».

- **Promociones**: 2x1, descuentos por volumen, precios de tarjeta de fidelización. Se scrapea el
  precio base.
- **Disponibilidad y stock.**
- **Identidad del producto entre supermercados.**
- **Moderación de emparejamientos erróneos**: si el emparejador clasifica mal un producto, nadie lo
  corrige desde la interfaz.
- **Preferencia de marca**: el usuario no puede pedir «leche Pascual». La marca se muestra en el
  resultado, pero no filtra ni ordena.
- **El precio es el del catálogo en línea, no el del lineal del punto de venta físico.** La
  aplicación relaciona precios con POIs concretos de Google Maps, y las cadenas varían precios por
  provincia o por tienda. Tiene que aparecer en la interfaz junto a la comparativa y en la memoria:
  es una limitación de la fuente de datos que afecta directamente a la promesa que se le hace al
  usuario.

## Potenciales futuras mejoras

Nada de esta sección entra en el alcance del TFG. Son posibilidades que se han hecho visibles
mientras se diseñaba el sistema y que conviene dejar anotadas: el esquema propuesto las admite sin
migración, y esa propiedad se pierde de vista si nadie la escribe.

### Perfil de atributos en el recomendador

`shopping_list_item` guarda `term_id`, no `item_id`; el concepto se obtiene por *join* con
`catalog_terms`. La escritura, por tanto, no pierde el detalle fino —queda registrado «Leche sin
lactosa», no solo «Leche»— aunque el recomendador agregue por concepto.

Eso abre una personalización que **no es co-ocurrencia, sino un reordenado posterior**: la matriz
se sigue calculando sobre conceptos, devuelve «Yogur», y después se elige qué término de «Yogur»
presentar según el perfil de atributos del usuario, deducido de los términos que ya tiene en sus
listas. Reutiliza `product_attributes.is_restrictive` tal cual: un atributo que en el escaneo es
filtro duro tampoco se relaja en una recomendación.

La variante ingenua —calcular la co-ocurrencia sobre `term_id` en vez de `item_id`— queda
descartada también aquí. El número de celdas de la matriz crece con el cuadrado del número de
claves, y pasar de unos 150 conceptos a varios cientos de términos reparte las mismas listas entre
muchas más celdas: con los volúmenes de usuarios previsibles no converge. La densidad del concepto
es justamente lo que lo hace buena clave.

Hay una condición que depende de decisiones todavía abiertas: si al eliminar una lista de la compra
se borran físicamente sus filas de `shopping_list_item`, desaparece el corpus del que sale la
matriz. Se decide al especificar los casos de uso de listas, antes que cualquier recomendador.

### Recuperación de listas desactivadas

`shopping_list` ya guarda `creation_date` y `deactivation_date`, y RN-70.3 conserva la lista
entera, incluidos los productos que quedaron sin comprar. Una papelera con plazo —«recuperar las
listas borradas en los últimos N días»— no necesitaría por tanto ninguna columna nueva. El plazo se
deja deliberadamente sin fijar: es una decisión de producto, no de diseño de datos.

Hay una asimetría que habría que resolver antes de ofrecerla: las listas con menos de dos productos
comprados se eliminan físicamente y **no serían recuperables**, mientras que el resto sí. Es
defendible —son listas de las que apenas se llegó a comprar nada— pero tiene que ser una decisión
consciente, no una sorpresa para quien intente recuperar una.

### Escaneo completo de una lista

El escaneo ignora los ítems ya comprados. Ofrecer al usuario la opción de forzar un escaneo
completo, incluyéndolos, es un parámetro booleano del caso de uso: omite el filtro `is_bought` =
FALSE y no toca ni el esquema ni la consulta.

### Seguimiento del precio entre escaneos

Guardar en cada ítem de la lista el resultado del último escaneo —precio más barato, sitio ganador
y fecha— permitiría que el segundo escaneo no dijese solo «1,29 € en Gadis», sino «1,29 € en Gadis,
ha bajado 0,10 € desde el 12 de agosto» o «ahora el más barato es Carrefour». Son unas pocas
columnas en `shopping_list_item`.

Dos cosas que hay que tener presentes el día que se aborde:

- **Hay que guardar también el `site_product_id`, no solo el precio.** Si entre un escaneo y otro
  gana un producto distinto, comparar los dos precios a secas anuncia una bajada que no ha
  existido: lo que ha cambiado es el producto, no su precio. Con el identificador guardado se
  pueden distinguir los dos mensajes, que para el usuario significan cosas diferentes.
- **Convierte el escaneo en una operación de escritura.** Hoy es una consulta pura; pasaría a
  modificar la lista, con lo que eso arrastra para el manejador y para el control de acceso.

No sustituye a `prices`, que es el histórico objetivo por producto y sitio. Esto es otra cosa: lo
que vio *este* usuario la última vez que escaneó *esta* lista.

### Índice GIN sobre `catalog_terms.attributes`

Valorado y **descartado**. `catalog_terms` son unos cientos de filas, y a esa escala el
planificador no elige el índice: recorrer la tabla entera evaluando `@>` sale más barato que bajar
por el GIN y volver al montón. Comprobado sobre PostgreSQL 18 con una tabla de 500 filas, dos
claves por fila y el índice creado: `EXPLAIN ANALYZE` devuelve `Seq Scan`, cinco páginas leídas. Un
GIN no es gratis —ocupa y se mantiene en cada escritura—, así que sería coste sin contrapartida.

El GIN sobre `attributes` se amortiza donde hay volumen, que es `site_products`, y ahí ya está
declarado. Con las mismas condiciones y 50 000 filas el planificador pasa a `Bitmap Index Scan`.

El mismo razonamiento roza al índice `gin_trgm_ops` sobre `catalog_terms.label` que este diseño sí
incluye: con unos cientos de filas tampoco es necesario. Se mantiene porque el autocompletado es la
única consulta en camino interactivo —se dispara en cada pulsación— y porque es la tabla que
crecería si el catálogo se ampliase. Consta como índice preventivo, no como optimización medida.

## Pruebas

Se aplica EC-60.1: obligatorio en tres sitios y solo en tres. Aquí caen dos.

**Obligatorios:**

1. **`ProductMatcher` (EC-60.1.1)** — las reglas de emparejamiento van a `Domain` como `RN`:
   acumulación de términos, anclaje al inicio, conflicto en clave restrictiva → pendiente,
   conflicto en relajable → clave descartada.
2. **Parseo de formatos externos (EC-60.1.3)** — precio en `es-ES` (`"1,29"` → 1.29, no 129;
   `"1.299,50"`), extracción de cantidad y unidad, normalización a €/l y €/kg.

**No obligatorios**, y no se escriben sin petición explícita (EC-60.3): la consulta SQL del
escaneo, los scrapers concretos —dependen de HTML de terceros y envejecen mal— y el
`BackgroundService`. Si se quisiera uno, el rentable sería el de la consulta contra una base de
datos real con datos semilla, porque es donde vive la lógica de la degradación.

## Impacto en los documentos

| Documento | Cambio |
|---|---|
| `arquitectura-de-datos.md` | Reescribir «Normalización de productos» y «Almacenamiento de precios». Añadir `catalog_terms`, `catalog_term_synonyms`, `product_attributes`, `site_products`, `prices`, `user_sites`. Modificar `shopping_list_item`. Eliminar la sección «Dudas», que queda respondida: se inserta, no se actualiza |
| `logica-de-negocio.md` | Dos decenas nuevas: **RN-50 Catálogo normalizado y emparejamiento** y **RN-60 Escaneo de precios**, dejando RN-30 y RN-40 libres para planos y listas, que en el documento irán antes |
| `especificacion-funcional.md` | CU-07 a CU-12: visualizar puntos de venta compatibles, suscribirse, desuscribirse, autocompletado del catálogo, escanear precios, generar listas por punto de venta. La pasada de scraping **no es un CU**: no la dispara un usuario, va como funcionalidad interna |
| `diseño-tfg.md` | El glosario gana *concepto*, *término del catálogo*, *oferta* y *atributo restrictivo / relajable*, más la advertencia de precio en línea frente a precio en el lineal |
| `stack_tech.md` | Las decisiones con sus alternativas descartadas, que es el formato de ese documento |
| `CLAUDE.md` | Los tres términos nuevos al vocabulario del dominio |

Se mantiene la convención de trazabilidad: cada `CU` enlaza sus `RN` y cada `RN` lista sus `CU`.
Los enlaces nuevos van con la ruta `/docs/...`, no la vieja `/Documentacion/...`.

## Impacto en el código

De esto no hay nada escrito todavía; todo es hacia adelante.

- **`Tfg.Domain`**: entidades `CatalogItem`, `CatalogTerm`, `ProductAttribute`, `SiteProduct`,
  `Price`, `UserSite`; `ProductMatcher` y las `RN` de partición restrictivos/relajables.
- **`Tfg.Application`**: `IAppDbContext` ampliado, puerto `ISiteScraper`, `IPriceScanRepository`
  (el único con SQL en crudo) y un manejador por `CU`.
- **`Tfg.Infrastructure`**: configuraciones con API fluida, la migración, los scrapers con
  AngleSharp, el `BackgroundService` y el *seeder* del catálogo.
- **`Tfg.Api`**: controladores `[ApiController]`.
- **`tfgweb`**: el autocompletado al añadir un ítem y la vista de comparativa.

Dos detalles que se olvidan y cuestan una tarde:

- **`pg_trgm` hay que habilitarla explícitamente** con `HasPostgresExtension("pg_trgm")` en
  `OnModelCreating`, para que la migración emita el `CREATE EXTENSION`.
- **El índice GIN sobre `attributes`** se declara con `HasMethod("gin")` en la configuración
  fluida, no a mano en la migración, o se pierde al regenerarla.

**Dependencias nuevas: ninguna** más allá de AngleSharp, ya decidida en `stack_tech.md`. `pg_trgm`
es una extensión de PostgreSQL, no un paquete. EC-80.3 respetado.

El orden de implementación no va en esta especificación: corresponde al plan de implementación.
