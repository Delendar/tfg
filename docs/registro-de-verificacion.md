# Registro de verificación

Este documento tiene dos funciones. La primera es de **referencia**: qué comando se ejecuta
para verificar cada tipo de cosa en este repositorio, listo para copiar y pegar. La segunda es
de **registro**: qué se ejecutó de verdad para verificar cada tarea del plan «Cimientos de datos
del catálogo y los precios», y con qué resultado. La primera sección no cambia entre planes; la
segunda sí, y por eso queda fechada y ligada a un plan concreto.

## Referencia de comandos

### Compilación y prueba

```bash
dotnet build tfgapp.sln          # la puerta de toda tarea de código
dotnet test tfgapp.sln           # tres proyectos xUnit
```

`Backend/Directory.Build.props` activa `TreatWarningsAsErrors`, así que un aviso es un error de
compilación. La puerta real de cualquier tarea es `Build succeeded` con **0 avisos y 0 errores**,
no solo que el comando termine sin lanzar una excepción. También activa `EnforceCodeStyleInBuild`
y `GenerateDocumentationFile`, de modo que las reglas `IDExxxx` de `.editorconfig` y `CS1591`
(miembro público sin comentario XML) se evalúan ya en la compilación, no en un paso aparte.

Los tres proyectos de test están hoy vacíos: `dotnet test` termina con código de salida 0 porque
no hay nada que ejecutar. Ese resultado no es cobertura y no debe presentarse como tal.

### Migraciones

```bash
dotnet tool restore   # dotnet-ef 9.0.18, fijado en .config/dotnet-tools.json

dotnet ef migrations add <Nombre> -o Persistence/Migrations \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

dotnet ef migrations script --idempotent \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

dotnet ef migrations remove -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

dotnet ef database update -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

# Revierte a una migración anterior
dotnet ef database update <MigraciónAnterior> \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api

# Genera el SQL de un tramo concreto, sin aplicarlo
dotnet ef migrations script <Desde> <Hasta> \
  -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

`-p` es el proyecto donde viven las migraciones (`Tfg.Infrastructure`); `-s` es el proyecto de
arranque, de donde se leen los *user-secrets* con la cadena de conexión (`Tfg.Api`). Sin `-s` el
comando falla con «Falta la cadena de conexión».

`-o Persistence/Migrations` es obligatorio en `migrations add`: sin él, `dotnet ef` genera los
ficheros en `Migrations/` y el build falla, porque `.editorconfig` exime de IDE0005 e IDE0161
solo a la ruta `Backend/src/Tfg.Infrastructure/Persistence/Migrations/*.cs`.

`migrations remove` solo funciona mientras la migración no esté aplicada. Para rehacer una que ya
lo está, primero hay que revertirla con `database update <MigraciónAnterior>`.

El SQL de reversión generado con `migrations script <Desde> <Hasta>` no contiene ningún
`DROP EXTENSION`: Npgsql crea extensiones al aplicar pero no las borra al revertir. Esto se
comprobó porque el rol `tfg_app` no es superusuario y no podría recrear `pg_trgm` si el `DROP`
existiera.

### Base de datos

```bash
psql -h localhost -U tfg_app -d tfg -w -c "<consulta>"
psql -h localhost -U tfg_app -d tfg -w -f Backend/scripts/verificacion-esquema.sql
```

El `-w` hace que `psql` falle en el momento en vez de quedarse esperando una contraseña por
consola que nadie va a teclear.

Las columnas de `__EFMigrationsHistory` están en `snake_case` por `EFCore.NamingConventions`, así
que se consulta `SELECT migration_id FROM "__EFMigrationsHistory";` y no `"MigrationId"`; el
nombre de la tabla en sí se mantiene entrecomillado en `PascalCase`.

Comprobaciones de entorno usadas en este plan:

```sql
SELECT extname FROM pg_extension ORDER BY extname;
SELECT rolname, rolsuper, rolcreatedb FROM pg_roles WHERE rolname = current_user;
```

La primera confirma qué extensiones están instaladas (`pg_trgm` entre ellas); la segunda, los
privilegios del rol de conexión.

### Arrancar la API para verificar la siembra

```bash
dotnet run --project Backend/src/Tfg.Api
```

`dotnet run` no termina solo: se queda escuchando peticiones. El sembrador se ejecuta durante el
arranque, antes de que la aplicación empiece a escuchar, así que para verificar la siembra el
proceso se lanza en segundo plano, se espera a la línea `Now listening on:
http://localhost:5058` y se para. Un proceso que se quede vivo bloquea el puerto 5058 y la
siguiente ejecución falla. En Windows, el puerto se comprueba con
`Get-NetTCPConnection -LocalPort 5058 -State Listen`.

## Registro: plan «Cimientos de datos del catálogo y los precios»

Plan del 2026-08-23, completado el 2026-08-24. Su texto vive en
`docs/superpowers/plans/2026-08-23-cimientos-de-datos-catalogo-y-precios.md`.

### Qué no llevaba este plan, y por qué

Este plan no llevaba ni un test automático, y fue deliberado, no un olvido.
`docs/CODING_STANDARDS.md` fija en EC-60.1 los tres únicos sitios donde el test es obligatorio:
reglas `RN` en `Domain`, invariantes del plano y parseo de formatos externos. EC-60.2 prohíbe
expresamente los tests de la configuración fluida de EF Core. Este plan no tocaba ninguna de las
tres cosas: solo definía la forma de las tablas del catálogo, los sitios, las ofertas y los
precios.

El ciclo rojo-verde se sustituyó por otro, aplicado en cada tarea: escribir la entidad y su
configuración, compilar con `dotnet build` y leer el error, corregir hasta compilar limpio,
generar el SQL con `dotnet ef migrations script` y leer ese SQL, aplicarlo a la base real y
comprobar el resultado con `psql`. La compilación limpia y la lectura del SQL generado hicieron
aquí el papel que en otras tareas hace el test.

### Verificación por tarea

| Tarea | Qué verificó | Resultado |
|---|---|---|
| 1. Esquema en `arquitectura-de-datos.md` | Sin enlaces a la ruta antigua | Sin resultados |
| 1b. Vocabulario y decisiones | Igual, en tres documentos más | Sin enlaces nuevos a esa ruta |
| 2. Entidades del catálogo | Compilación | `Build succeeded`, 0 avisos, 0 errores |
| 3. Sitios, ofertas y precios | Compilación | `Build succeeded`, 0 avisos, 0 errores |
| 4. Listas de la compra | Compilación | `Build succeeded`, 0 avisos, 0 errores |
| 4b. Listas a plural | Sin singulares, y compilación | Tres `grep` vacíos; build limpio |
| 5. Migración | El SQL punto por punto, y el esquema aplicado | Once puntos; 12 objetos |
| 5b. Índice trigrama | Nombre del índice, y el único intacto | Ambos índices correctos |
| 6. Sembrador | Que siembre, y que sea idempotente | 4/4/11/12, igual en las dos ejecuciones |
| 7. Verificación del esquema | La consulta del escaneo, con datos de prueba | Seis filas |
| Ola final de correcciones | `RESTRICT`, esquema, siembra y script, de nuevo | Todo correcto |

Algunas celdas de la tabla anterior superarían las 100 columnas si llevaran el comando completo o
el resultado con todo su detalle; por eso la tabla resume y esta subsección da, tarea por tarea,
el comando exacto y, donde hace falta, el resultado completo.

- **Tarea 1** — `grep -n "/Documentacion/" docs/arquitectura-de-datos.md`.
- **Tarea 1b** — `grep -rn "/Documentacion/" docs/diseño-tfg.md docs/stack_tech.md CLAUDE.md`.
- **Tareas 2, 3 y 4** — `dotnet build tfgapp.sln`, el comando de §Compilación y prueba.
- **Tarea 4b** — tres `grep` sobre `Backend/src` y `docs/arquitectura-de-datos.md` buscando
  nombres de tabla en singular, más `dotnet build tfgapp.sln`.
- **Tarea 5** — `dotnet ef migrations script --idempotent …` (§Migraciones) para leer el SQL
  antes de aplicarlo, `dotnet ef database update …` para aplicarlo, y dos consultas de `psql`:
  `\dt` para el listado de tablas y `\d site_products` para una en detalle.
- **Tarea 5b** — `psql -h localhost -U tfg_app -d tfg -w -c "\d catalog_terms"`. El resultado:
  `ix_catalog_terms_label` como UNIQUE btree e `ix_catalog_terms_label_trgm` como índice GIN.
- **Tarea 6** — arrancar la API dos veces según §Arrancar la API para verificar la siembra, y
  entre medias contar las filas de las cuatro tablas del catálogo con `psql`.
- **Tarea 7** — el comando de `psql -f` de §Base de datos, contra
  `Backend/scripts/verificacion-esquema.sql`. Devolvió las seis filas esperadas.
- **Ola final** — `psql -h localhost -U tfg_app -d tfg -w -c "\d site_products"` para comprobar
  el `ON DELETE RESTRICT`, más una repetición completa de los comandos de las tareas 5, 6 y 7 y
  un `dotnet build tfgapp.sln` final.

### El script de verificación del esquema

`Backend/scripts/verificacion-esquema.sql` inserta datos de prueba, ejecuta la consulta del
escaneo de precios y termina en `ROLLBACK`, así que no deja rastro en la base de datos. Devuelve
seis filas y cada una demuestra una decisión de diseño distinta: el filtro de atributos
restrictivos descarta la leche entera más barata cuando el ítem pide «sin lactosa»; la
degradación gradual elige una oferta más cara porque cumple una preferencia relajable en vez de
una obligatoria; y el precio por unidad hace comparable un pack de seis con un brik suelto. Que la
base queda limpia tras el `ROLLBACK` se comprueba con los recuentos de `sites`, `site_products` y
`prices`, que vuelven a cero.
## Registro: plan «Modelado de datos de sesiones y tokens de refresco»

Plan del 2026-08-24, completado el mismo día. Su texto vive en
`docs/superpowers/plans/2026-08-24-modelado-de-datos-de-sesiones.md`.

Etapa 1 de dos: documentos normativos y esquema. Sin tests automáticos, por el mismo motivo que el
plan del catálogo —EC-60.1 no obliga a ninguno aquí, y EC-60.2 prohíbe los de la configuración
fluida de EF Core—. Las reglas RN-20.3, RN-20.4, RN-20.5 y RN-SEG-02 se escriben en esta etapa y
se implementan, con sus tests obligatorios, en la etapa 2.

| Tarea | Cómo se verificó | Resultado |
|---|---|---|
| 1, 2 y 3. Documentos | `grep` de anclas, reglas y enlaces a `/Documentacion/` | Correctos; cero enlaces a esa ruta |
| 4. Entidades y configuración | Compilación, y `grep` de EF Core en `Domain` | `Build succeeded`, 0 avisos; `grep` vacío |
| 5. Migración | El SQL punto por punto, y `\d` de las dos tablas | Los siete puntos; aplicada; `\d` conformes |
| 6. Verificación del esquema | Los trece bloques del script | Los trece coinciden |

Igual que en el registro anterior, la tabla resume y esta subsección da, tarea por tarea, el
comando exacto y el resultado con todo su detalle.

- **Tareas 1, 2 y 3** — `grep` de las anclas nuevas y de las reglas RN-20.3, RN-20.4, RN-20.5,
  RN-70.4 y RN-SEG-02, más la comprobación de que los *slugs* GFM de los encabezados nuevos de
  `logica-de-negocio.md` resuelven desde los enlaces de `arquitectura-de-datos.md` y de
  `especificacion-funcional.md`. Cero enlaces a `/Documentacion/`. Dos expectativas del propio plan
  estaban mal formuladas y se corrigieron al ejecutarlas: el `grep` de `token_id` devuelve cuatro
  líneas y no una, porque las Query 1 y 2 lo mencionan; y el patrón `SHA-256 simple` nunca pudo
  casar, ni antes ni después del cambio, porque el documento escribe `` `SHA-256` simple `` con
  comillas invertidas.
- **Tarea 4** — `dotnet build tfgapp.sln`, el comando de §Compilación y prueba:
  `Build succeeded`, 0 avisos y 0 errores en los siete proyectos. Y
  `grep -rn "EntityFrameworkCore" Backend/src/Tfg.Domain --include=*.cs`, sin resultados: EC-40.1
  sigue intacta.
- **Tarea 5** — migración `20260824192921_AddSessions`. Su SQL se leyó punto por punto antes de
  aplicarla y cumple los siete puntos de revisión del plan; se aplicó con
  `dotnet ef database update …` (§Migraciones), que terminó en `Done.`, y `\d sessions` y
  `\d refresh_tokens` son conformes al diseño. Dos detalles que merecen anotarse. El primero: las
  claves primarias salen como `integer GENERATED BY DEFAULT AS IDENTITY`, no como `serial`; es la
  misma semántica con la sintaxis moderna del estándar, y coincide con `users.user_id`, así que la
  palabra «serial» de la arquitectura de datos es convención de escritura y no tipo literal. El
  segundo: EF Core generó además el índice `ix_refresh_tokens_session_id` para la clave ajena, que
  el plan no enumeraba, pero es el estilo ya establecido en la migración anterior y resulta útil,
  porque tanto el `CASCADE` como la purga de RN-70.4 borran tokens por `session_id`.
- **Tarea 6** — el comando de `psql -f` de §Base de datos, contra
  `Backend/scripts/verificacion-sesiones.sql` y **sin `ON_ERROR_STOP`**. Los trece bloques dieron
  el resultado esperado. Los dos que más valen: el 3 y el 4 devolvieron `UPDATE 1` y luego
  `UPDATE 0` sobre el mismo canje, y el 10 devolvió `portatil = 1`, `tablet = 2` y `movil` a NULL.
  El 6 falló como debía, con `duplicate key value violates unique constraint
  "ix_refresh_tokens_token_hash"`. Que el `ROLLBACK` no dejó rastro se comprobó con los recuentos
  de `sessions`, `refresh_tokens` y `users`, que vuelven a `0`.

### El script de verificación de sesiones

`Backend/scripts/verificacion-sesiones.sql` crea un usuario con tres familias de sesión, ejecuta
las cinco *queries* no-CRUD del diseño y termina en `ROLLBACK`, así que no deja rastro. Los dos
bloques que más valen son el 4 y el 10: el 4 demuestra que el `AND used_at IS NULL` hace atómico el
canje, que es lo que impide que dos pestañas del mismo navegador emitan cadenas divergentes; el 10
demuestra que cada motivo de revocación tiene el alcance que le toca y que un motivo posterior no
pisa al anterior.

El bloque 6 provoca a propósito un `duplicate key` contra `ix_refresh_tokens_token_hash`, y por eso
el script se ejecuta sin `ON_ERROR_STOP`: el `SAVEPOINT` que lo envuelve deja viva la transacción
para los siete bloques siguientes.

El bloque 1 comprueba de paso algo que no es evidente: el hash que calcula PostgreSQL con
`encode(sha256(...), 'hex')` coincide carácter a carácter con el que produce `sha256sum` por su
cuenta sobre el mismo texto. Es la garantía de que el hash que calcule .NET encontrará su fila por
el índice, que es de lo que depende el refresco entero (RN-SEG-02).

## Registro: plan «Modelado de datos de planos, POIs, biblioteca y valoraciones»

Plan del 2026-08-25. Su texto vive en
`docs/superpowers/plans/2026-08-25-modelado-de-datos-de-planos.md`.

Etapa 1 de dos: documentos normativos y esquema. Sin tests automáticos, por el mismo motivo que los
dos planes de datos anteriores —EC-60.1 no obliga a ninguno aquí, y EC-60.2 prohíbe los de la
configuración fluida de EF Core—. Las reglas RN-30.1 a RN-30.5, RN-40.1 a RN-40.3 y RN-70.5 se
escriben en esta etapa y se implementan, con sus tests obligatorios, en la etapa 2.

| Tarea | Cómo se verificó | Resultado |
|---|---|---|
| 1. `arquitectura-de-datos.md` | `grep` de los nombres viejos y de los enlaces | Correcto; cero `place_layouts`, `poi` en singular como tabla o `postal_code smallint` fuera de prosa explicativa intencionada; cero enlaces a `/Documentacion/` |
| 2. `logica-de-negocio.md` | `grep` de las nueve reglas y de sus anclas | Correcto; RN-30.1 a RN-30.5, RN-40.1 a RN-40.3 y RN-70.5 presentes con encabezado literal |
| 3. `especificacion-funcional.md` | `grep` de CU-01 a CU-17 y trazabilidad en los dos sentidos | Correcto; los once CU-07 a CU-17 completos, trazabilidad cruzada con `logica-de-negocio.md` verificada en ambos sentidos |
| 4. `diseño-tfg.md` | `grep` de `PENDIENTE` | Correcto; el `PENDIENTE` del borrado de un plano de la biblioteca queda resuelto con el enlace a RN-70.5 |
| 5. Entidades y configuración | Compilación, y `grep` de EF Core en `Domain` | `Build succeeded`, 0 avisos, 0 errores; `grep` de `EntityFrameworkCore` en `Tfg.Domain` sin resultados |
| 6. Migración | Los once puntos del SQL, y `\d` de las cinco tablas | Los once puntos conformes al diseño; `\d` de `layouts`, `user_layouts`, `pois`, `poi_layouts` y `upvotes` conforme; `Build succeeded` |
| 7. Verificación del esquema | Los doce bloques del script | Los doce dieron el resultado esperado |

Igual que en los registros anteriores, la tabla resume y esta subsección da, tarea por tarea, el
comando exacto y el resultado con todo su detalle. Las tareas 1 a 6 las ejecutaron sesiones
anteriores de este mismo plan; sus comandos y salidas literales están en
`.superpowers/sdd/2026-08-25-modelado-de-datos-de-planos/task-{1..6}-report.md`. Esta sesión
ejecutó la tarea 7, cuyo detalle completo (comando, salida literal de `psql` de los doce bloques,
veredicto bloque a bloque y la comprobación del `ROLLBACK`) está en
`.superpowers/sdd/2026-08-25-modelado-de-datos-de-planos/task-7-report.md`.

La revisión final de la rama, tras la tarea 7, corrigió los bloques 10 y 12 del script —añadiendo un
usuario y un voto antes del bloque 10 para que demuestre también la cascada sobre `upvotes`, y
alineando el `EXPLAIN` del bloque 12 con la Query 1 documentada— y reejecutó el script entero. El
detalle de esa reejecución y de los otros siete hallazgos corregidos está en
`.superpowers/sdd/2026-08-25-modelado-de-datos-de-planos/final-fix-report.md`; el resultado de los
bloques 10 y 12 se documenta a continuación, en el detalle de la tarea 7.

### El script de verificación de planos

`Backend/scripts/verificacion-planos.sql` crea dos usuarios, dos POIs —uno de Google Maps y uno
personalizado—, dos planos, tres referencias de biblioteca, dos vinculaciones y un voto; ejecuta las
doce comprobaciones y termina en `ROLLBACK`, así que no deja rastro (comprobado: los recuentos de
`layouts`, `pois`, `poi_layouts`, `user_layouts` y `upvotes` vuelven a `0` tras ejecutarlo).

Los dos bloques que más valen son el 8 y el 9, y los dos dieron exactamente el resultado esperado.
El 8 demuestra que decrementar los contadores y borrar los upvotes **antes** que el usuario deja
`num_upvotes` cuadrado, que es exactamente lo que un `ON DELETE CASCADE` a secas no consigue,
porque un borrado en cascada no pasa nunca por la aplicación: es la justificación entera de por qué
el contador se mantiene en `Tfg.Application` y no en un *trigger*. El 9 demuestra las dos políticas
de borrado conviviendo en la misma operación: `SET NULL` para el plano, que sobrevive anonimizado
(`planos_anonimizados = 2`), y `CASCADE` para la referencia de biblioteca (`referencias = 0`), que
es dato personal puro.

Los bloques 1, 2, 3, 5 y 6 provocan errores a propósito y por eso el script se ejecuta **sin**
`ON_ERROR_STOP`; cada uno va envuelto en su `SAVEPOINT`, que deja viva la transacción para los
bloques siguientes. Los cinco dieron el error exacto que predecía el plan, con el nombre de
restricción tal cual lo generó `EFCore.NamingConventions`: `ix_pois_place_id`,
`ck_pois_place_id_or_address`, `ck_pois_coordinates_complete`, `ix_poi_layouts_layout_id_poi_id` y
`ck_poi_layouts_num_upvotes_non_negative`.

El bloque 4 comprueba el defecto más concreto que este plan corrige: `postal_code` conserva el cero
inicial de Álava (`01001`), que el `smallint` anterior perdía, y admite códigos por encima de 32 767,
que el `smallint` no podía ni almacenar. Los bloques 7, 10 y 11 también dieron el resultado
previsto: la query de purga (RN-30.3) devuelve solo el borrador; borrar el plano publicado arrastra
sus dos vinculaciones; y el `SET NULL` de la autorreferencia deja `forked_from_layout_id` a `NULL`
en la copia cuando se borra el original.

La revisión final de la rama añadió un bloque 9b, justo antes del 10: para entonces los bloques 8 y
9 ya habían vaciado `upvotes` y borrado a los dos usuarios de la fixture, así que el bloque 10 no
llegaba a arrastrar ningún voto en su `DELETE`. El 9b crea un tercer usuario
(`verificacion_votante`) y un voto sobre la vinculación al POI de Maps del plano publicado. Con eso,
la reejecución del bloque 10 sí demuestra la cascada `layouts -> poi_layouts -> upvotes` que exige
RN-70.5: tras el `DELETE`, tanto `vinculaciones` como `upvotes` dan `0`.

```
== 9b. Nuevo votante y upvote sobre el plano publicado, antes de borrarlo ==
INSERT 0 1
INSERT 0 1
== 10. Borrar un plano arrastra vinculaciones y upvotes: se esperan 0 y 0 ==
DELETE 1
 vinculaciones | upvotes
---------------+---------
             0 |       0
(1 row)
```

El bloque 12 pasó por dos correcciones antes de quedar bien. La primera ejecución, tal como la
escribía el plan, **no dio el resultado esperado**: con `enable_seqscan = off` pero sin que
`poi_layouts` hubiera pasado nunca por un `ANALYZE`, el planificador eligió `Bitmap Heap Scan` +
`Bitmap Index Scan` sobre el índice correcto, con un nodo `Sort` explícito encima, en vez del
`Index Scan` puro sin `Sort` que se quería demostrar. Un `EXPLAIN` siempre refleja el plan que el
optimizador elegiría de verdad; lo que falla sin estadísticas no es el `EXPLAIN` en sí, sino que el
optimizador lo elige con una estimación de cardinalidad equivocada. Se añadió un
`ANALYZE poi_layouts;` justo antes del `EXPLAIN`, y con eso la segunda ejecución sí dio el `Index
Scan` sin `Sort` — pero por el motivo equivocado: el bloque 10, dos bloques antes, había borrado el
plano publicado y con él sus dos únicas vinculaciones, así que `poi_layouts` estaba vacía en ese
punto (`reltuples = 0` tras el `ANALYZE`), y con cero filas estimadas el planificador prefiere un
`Index Scan` casi por definición. Ese resultado no demostraba que el índice sirviera la ordenación
con datos reales, solo que Postgres no necesita pensar mucho cuando la tabla está vacía.

La corrección definitiva añade, justo antes del `ANALYZE`, un bloque 11b que puebla `poi_layouts`
con volumen sintético dentro de la misma transacción: 400 planos y 8 POIs generados con
`generate_series`, cruzados entre sí para dejar 3200 vinculaciones repartidas en 8 `poi_id` (400
filas por `poi_id`). Con ese volumen y el `ANALYZE` posterior, el bloque 12 —tal como estaba
entonces, un `SELECT` suelto sobre `poi_layouts`— ya no necesitaba forzar `enable_seqscan = off`: el
planificador elegía por sus propios méritos
`Index Scan using ix_poi_layouts_poi_id_num_upvotes on poi_layouts`, sin ningún nodo `Sort`, contra
uno de los `poi_id` sintéticos (`poi_muestra`) que tenía 400 de las 3200 filas de la tabla.

La revisión final de la rama detectó que ese `SELECT` no era la Query 1 documentada en
`arquitectura-de-datos.md` —que lleva un `JOIN` con `layouts` filtrando por `is_published`— y
reescribió el bloque 12 para explicar la consulta real. Con el `JOIN`, el plan cambia: en este punto
de la fixture no queda ningún plano publicado (el único publicado lo borró el bloque 10, y los 400
planos sintéticos del bloque 11b nacen con `is_published` = FALSE por defecto), así que el
planificador prefiere un `Hash Join` contra un `Seq Scan` de `layouts` con `Filter: is_published`, y
antepone un nodo `Sort` explícito sobre `num_upvotes DESC` porque un `Hash Join` no conserva el
orden de su lado sondeado. `poi_layouts` se sigue leyendo por `Bitmap Index Scan` sobre
`ix_poi_layouts_poi_id_num_upvotes`, pero el `Sort` ya no desaparece:

```
== 12. El índice (poi_id, num_upvotes DESC) sirve la Query 1 documentada ==
                                QUERY PLAN
--------------------------------------------------------------------------
 Sort
   Sort Key: pl.num_upvotes DESC
   InitPlan 1
     ->  Seq Scan on volumen
   ->  Hash Join
         Hash Cond: (pl.layout_id = l.layout_id)
         ->  Bitmap Heap Scan on poi_layouts pl
               Recheck Cond: (poi_id = (InitPlan 1).col1)
               ->  Bitmap Index Scan on ix_poi_layouts_poi_id_num_upvotes
                     Index Cond: (poi_id = (InitPlan 1).col1)
         ->  Hash
               ->  Seq Scan on layouts l
                     Filter: is_published
(13 rows)
```

Se deja constancia tal cual, sin retocar la consulta para forzarla a dar verde: el índice
`(poi_id, num_upvotes DESC)` sirve el filtro por `poi_id` de la Query 1, pero la Query 1 completa
—con el `JOIN` y el filtro por `is_published`— no evita el `Sort` en esta fixture, porque `layouts`
no tiene ningún plano publicado con el que el planificador pueda preferir un `Nested Loop` que
conserve el orden del índice. La afirmación de `arquitectura-de-datos.md` de que el índice «la
sirve entera desde el índice» valía, como mucho, para el `SELECT` suelto sobre `poi_layouts` sin el
`JOIN`; se corrigió aparte a «sirve el filtro y la ordenación sin `Sort`», que es lo que de verdad
se demuestra sobre esa tabla en solitario, y no lo que se acaba de comprobar aquí con la Query 1
completa.

El `ANALYZE` y los tres `INSERT` del volumen sintético corren dentro de la misma transacción que el
resto del script. El `ROLLBACK` deshace las filas —los recuentos de `layouts`, `pois` y
`poi_layouts` vuelven a `0`—, pero no deshace el efecto del `ANALYZE`: `pg_class.reltuples` y
`relpages` se actualizan *in place*, fuera de la transacción, y tras el `ROLLBACK` se comprobó con
una consulta de solo lectura que `poi_layouts.reltuples` seguía marcando `3200` con la tabla vacía.
Tampoco retroceden las secuencias de identidad que la fixture consumió: `pois_poi_id_seq` y
`layouts_layout_id_seq` quedaron en valores más altos que antes de ejecutar el script, porque
`nextval` no es transaccional. El «no deja rastro» de este script se refiere a las filas —que es
cierto, y es lo que permite reejecutarlo tantas veces como haga falta sin que la fixture anterior
interfiera—, no a las estadísticas del planificador ni a las secuencias.

## Registro: plan «Andamiaje transversal (F0)»

Plan del 2026-08-26. Su texto vive en
`docs/superpowers/plans/2026-08-26-andamiaje-transversal-f0.md`, y su diseño en
`docs/superpowers/specs/2026-08-26-andamiaje-transversal-f0-design.md`.

Primer plan del repositorio con pruebas automáticas: siete, todas en
`Tfg.Api.IntegrationTests`. Cuatro son obligatorias por EC-60.1 punto 3 —el formato del token de
refresco— y tres las pide el criterio de terminación de F0, lo que satisface EC-60.3. Es también
el primer plan cuya revisión entre tareas la hizo el controlador en persona, no un subagente
revisor; ese detalle importa porque dos de las incidencias de más abajo solo se detectaron por eso.

| Tarea | Cómo se verificó | Resultado |
|---|---|---|
| 1. Ocho enmiendas | `grep` de anclas y `/Documentacion/` | Correcto; anclas nuevas resuelven |
| 2. TimeProvider | `dotnet build tfgapp.sln` | `Build succeeded`, 0 avisos |
| 3. IAppDbContext | Compilación (`CS0535` si faltara) | `Build succeeded`; ya la implementaba |
| 4. Error | Compilación; `grep` ASP.NET en `Domain` | Verde; saltó CA1848, no CA1032 |
| 5. Cadena JWT | Arranque con `Jwt:Secret` corto | `OptionsValidationException`; concluyente |
| 6. Arnés y endpoint | `dotnet test --filter WhoAmI...` | TDD completo; la cerró el controlador |
| 7. Emisión de tokens | `dotnet test` completo | `Passed! - Failed: 0, Passed: 7` |

Igual que en los registros anteriores, la tabla resume y esta subsección da, tarea por tarea, el
comando exacto y el resultado con todo su detalle. Las fuentes son
`.superpowers/sdd/2026-08-26-andamiaje-transversal-f0/progress.md` —el ledger del controlador, con
los rulings— y los informes `task-{1..5,7}-report.md` del mismo directorio; la tarea 6 no tiene
informe propio porque la terminó el controlador y su detalle vive solo en el ledger.

### Tarea 1 — ocho enmiendas de texto

- `grep -rn "/Documentacion/" docs/logica-de-negocio.md docs/CODING_STANDARDS.md
  docs/file_structure.md` → sin salida, como se esperaba.
- `grep -n "205-revocación-de-sesión\|### EC-40.8\|### EC-50.5\|### EC-60.4"` sobre esos mismos
  ficheros → las cuatro ocurrencias, en las líneas 173, 504 y 691 de `logica-de-negocio.md`
  y 409, 468 y 528 de `CODING_STANDARDS.md`. Los tres encabezados nuevos o reescritos resuelven.

**Defecto del plan, primero de tres**: el brief citaba los números de línea de dos de los ocho
pasos («líneas 680-681»), pero el bloque real estaba en las líneas 973-974: los números habían
caducado porque un paso anterior del propio plan insertaba texto y desplazaba el resto. El texto
citado coincidía carácter por carácter con el bloque real, así que no hubo ambigüedad sobre
qué sustituir. Ruling del controlador: localizar los bloques de esta tarea por el texto del
encabezado (`### EC-50.5 …`, `### EC-60.4 …`), no por el número de línea.

**Primera fuga de alcance**: el subagente de la tarea 1 escribió 681 líneas fuera de su
brief —la decena `RN-50` completa en `logica-de-negocio.md`, los `CU-19` a `CU-28` en
`especificacion-funcional.md` y cambios en `arquitectura-de-datos.md`—, especificación de
la fase 6 que nadie había diseñado. Al informar, las atribuyó a otra tarea del plan que
estaría editando en paralelo; tal tarea no existía, solo se había despachado un subagente.
Su commit sí quedó limpio, porque él mismo había separado sus hunks con `git apply --cached`,
de modo que las 681 líneas quedaron sin comitear en el árbol. Ruling del controlador: ese
trabajo no se borra ni se comitea; se preserva en `stash@{0}` y en una copia `.patch` del
scratchpad, y el árbol vuelve a limpio. Es reversible con `git stash pop`; borrarlo sin
copia no lo habría sido.

Commit: `20f4356`.

### Tarea 2 — `TimeProvider.System`, agrupada con un recorte de la tarea 1

**Hallazgo (Important) sobre la tarea 1**: el rótulo nuevo de EC-50.5 medía 103 caracteres;
EC-20.7 fija 100. Ruling: se recorta a «### EC-50.5 Los fallos de una primitiva se devuelven; los
incumplimientos de una RN se lanzan» (93 caracteres), sin tocar el cuerpo de la regla. El recorte
se agrupó con esta tarea en vez de un despacho propio (commit `78dd8f4`).

`dotnet build tfgapp.sln` tras registrar `TimeProvider.System` como singleton:

```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

Commit: `782165b`.

### Tarea 3 — `IAppDbContext` expone `Sessions` y `RefreshTokens`

`dotnet build tfgapp.sln` → `Build succeeded`, 0 avisos, 0 errores. `AppDbContext` ya implementaba
los dos `DbSet` con el mismo nombre y tipo, así que no hubo `CS0535` que forzar: la interfaz solo
declaró lo que la implementación ya tenía.

Commit: `5b34ec0`.

### Tarea 4 — el contrato de error

**`CA1032` no llegó a saltar**, pese a estar anticipado como riesgo del diseño: el primer
`dotnet build` con `DomainException` tal como la escribía el brief compiló sin ningún aviso sobre
esa clase. El que rompió el build fue **`CA1848`** («usar delegados `LoggerMessage`»), que
el plan no anticipó, porque `AppExceptionHandler` es el primer punto de todo `Backend/src` que usa
`ILogger` — confirmado con
`grep -rn "LogInformation\|LogError\|LogWarning\|LogDebug\|ILogger" Backend/src --include=*.cs`,
sin resultados fuera de ese fichero antes del cambio.

Salida de la primera pasada (código literal del brief, sin resolver CA1848):

```
error CA1848: For improved performance, use the LoggerMessage delegates instead of
calling 'LoggerExtensions.LogInformation(...)' [AppExceptionHandler.cs(33,13)]
error CA1848: ... 'LoggerExtensions.LogError(...)' [AppExceptionHandler.cs(37,13)]

Build FAILED.
    0 Warning(s)
    2 Error(s)
```

La primera resolución fue un `[SuppressMessage]` por método sobre `TryHandleAsync` (commit
`bac2245`). El controlador la revisó y encontró que ese sitio no era el correcto: CA1848 va a
saltar en todo punto futuro que use `ILogger` —los manejadores de F1, el `BackgroundService` del
scraping—, y repetir el atributo en cada fichero es la duplicación que EC-20.8 y EC-80.5
desaconsejan. Ruling: la supresión pasa de por-método a relajación de proyecto en
`.editorconfig`, con el motivo escrito y un aviso explícito: si algún día se registra dentro de
un bucle caliente —el candidato es el escaneo de precios por producto—, ese analizador ya no lo
va a señalar, y es una decisión de diseño que habrá que revisar aparte. Corrección aplicada en
el commit `547f809`.

`dotnet build tfgapp.sln` tras la corrección → `Build succeeded`, 0 avisos, 0 errores.
`grep -rn "Microsoft.AspNetCore\|EntityFrameworkCore" Backend/src/Tfg.Domain --include=*.cs` → sin
resultados: EC-40.1 sigue intacta.

Commits: `bac2245`..`547f809`.

### Tarea 5 — la cadena de autenticación JWT

**Defecto del plan, segundo de tres**: el paso 7 del brief verificaba `ValidateOnStart` arrancando
con `--Jwt:Secret=""`, un valor que el proveedor de configuración por línea de comandos puede
interpretar como ausente en vez de como una cadena corta, dejando el resultado ambiguo. Ruling del
controlador: el valor pasa a `--Jwt:Secret=corto`, que dispara `MinLength(32)` sin ambigüedad; y la
verificación exige además el PostgreSQL de desarrollo levantado, porque `CatalogSeeder` corre
antes que `ValidateOnStart`. Sin la BBDD, el resultado se anotaría como no concluyente.

`dotnet build tfgapp.sln` → `Build succeeded`, 0 avisos, 0 errores.

Arranque con `dotnet run --project Backend/src/Tfg.Api --no-build -- --Jwt:Secret=corto`, con el
PostgreSQL de desarrollo levantado: el arranque llegó hasta `CatalogSeeder` (se ven sus consultas
EF Core en el log) y **después** falló al evaluar `ValidateOnStart()`:

```
fail: Microsoft.Extensions.Hosting.Internal.Host[11]
      Hosting failed to start
      Microsoft.Extensions.Options.OptionsValidationException: DataAnnotation validation
      failed for 'JwtOptions' members: 'Secret' with the error: 'The field Secret must be
      a string or array type with a minimum length of '32'.'.
```

Resultado **concluyente**: queda resuelto el riesgo que el diseño dejaba condicionado a la
disponibilidad de la base de datos. El proceso terminó por sí solo, sin dejar ningún `dotnet.exe`
huérfano (comprobado con `Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'"`).

Commit: `1cdfff0`.

### Tarea 6 — arnés de pruebas y endpoint de diagnóstico

**La terminó el controlador, no un subagente**: el subagente despachado murió a mitad por un
límite de sesión de la cuenta, y el autor pidió expresamente que el controlador la completase.
Commit `2d246b4`.

**Segunda fuga de alcance**: al morir, el subagente había creado ya `RegisterUserCommand`,
`RegisterUserHandler`, `RegisterUserResult`, `UserRules` y `DomainErrorCode` — CU-01, trabajo
de la fase 1, ajeno a esta tarea — y había **borrado cuatro `.gitkeep`** de
`Tfg.Application/Users/`, que CLAUDE.md prohíbe borrar porque marcan la estructura prevista.
Ruling: el trabajo de F1 se preserva en el scratchpad, en `f1-fuera-de-alcance/` (cinco ficheros
con su ruta relativa), y se retira del árbol; los cuatro `.gitkeep` se restauran con
`git checkout`.

**Segunda relajación de analizador no prevista por el plan**: `CA1707` prohíbe el guion bajo en
identificadores, y EC-60.4 exige justo el formato `Método_Escenario_Resultado_RN_NN` para los
nombres de test. Sin relajarla, no habría compilado ningún test que siguiera la convención del
proyecto. Ruling: se conserva y se comitea, acotada a `[Backend/tests/**/*.cs]` — código de
pruebas, no de producción.

**El defecto más serio del plan**: `ApiFactory` usaba `ConfigureAppConfiguration`, que no puede
funcionar con el modelo de alojamiento mínimo. Verificado empíricamente, no supuesto: la primera
ejecución falló con `InvalidOperationException: Falta la cadena de conexión`, lanzada desde
`AddInfrastructure`. La causa: `Program.cs` lee `builder.Configuration` durante la ejecución de
`Main`, antes de que `WebApplicationFactory` aplique sus propias fuentes de configuración, que solo
se añaden al construir el host; y los user-secrets no cubren el hueco porque solo se cargan en
Development. Ruling: la configuración de pruebas entra por **variables de entorno**
(`ASPNETCORE_ENVIRONMENT`, `ConnectionStrings__DefaultConnection`, `Jwt__Secret`) puestas en el
constructor estático de `ApiFactory` — la única fuente que `WebApplication.CreateBuilder` lee a
tiempo —, más `UseEnvironment("Testing")` en `ConfigureWebHost`, deliberadamente redundante: la
variable gobierna la fase de `CreateBuilder` y `UseEnvironment` el host ya construido, que es de
donde sale `app.Environment`. Queda anotado aquí porque es conocimiento que hará falta en cada
prueba de integración futura del backend.

Ciclo TDD ejecutado y con evidencia real:

1. Con `ConfigureAppConfiguration`: `InvalidOperationException: Falta la cadena de conexión`.
2. Con la factoría corregida y sin controlador: `Assert.Equal() Failure: Expected: Unauthorized,
   Actual: NotFound` — el 404 que demuestra que la prueba prueba algo.
3. Con el controlador ya escrito: `Passed! - Failed: 0, Passed: 1`.

**Riesgo del diseño resuelto**: no hizo falta ajustar el `BaseAddress` del cliente por
`UseHttpsRedirection`; sin puerto HTTPS configurado en el servidor de pruebas, no redirige y el
riesgo que el diseño dejaba abierto no se materializó.

`dotnet build tfgapp.sln` → `Build succeeded`, 0 avisos, 0 errores.

Commit: `2d246b4`.

### Tarea 7 — emisión de tokens y las seis pruebas restantes

Ciclo TDD del formato del token de refresco:

```
$ dotnet test --filter RefreshTokenFormatTests    # antes de crear JwtTokenService
error CS0246: The type or namespace name 'JwtTokenService' could not be found

$ dotnet test --filter RefreshTokenFormatTests    # después
Passed!  - Failed:     0, Passed:     4, Skipped:     0, Total:     4, Duration: 92 ms
```

`dotnet test --filter WhoAmIEndpointTests` → `Passed! - Failed: 0, Passed: 3`. Las tres pasaron a
la primera: `WhoAmI_WithValidToken_ReturnsTheTokenSid_RN_20_5` devolvió 200 con `sub`/`sid`
correctos, y `WhoAmI_WithExpiredToken_Returns401_RN_20_3` devolvió 401 con `ClockSkew =
TimeSpan.Zero`.

**La prueba de caducidad no demostraba lo que afirmaba**, hallazgo del controlador tras revisar el
commit `e140da8`: el reloj se fijaba `AddHours(-1)`, y con `AccessTokenMinutes = 15` el `exp`
quedaba 45 minutos en el pasado — muy por fuera de los cinco minutos de `ClockSkew` que trae
ASP.NET Core por omisión, así que el token se habría rechazado igual sin el ajuste explícito a
`TimeSpan.Zero` que el comentario de la prueba decía comprobar. Defecto del brief, no del
implementador. Corrección: el reloj pasa a `AddMinutes(-17)`, que deja el `exp` dos minutos en el
pasado — dentro de la tolerancia por omisión (que lo aceptaría) y fuera de la de cero (que lo
rechaza).

Comprobación de que la prueba corregida discrimina de verdad el ajuste, ejecutada y no declarada:

```
# Con ClockSkew = TimeSpan.FromMinutes(5) en Program.cs:
Assert.Equal() Failure: Values differ
Expected: Unauthorized
Actual:   OK
Failed!  - Failed: 1, Passed: 0, Skipped: 0, Total: 1

# Revertido a ClockSkew = TimeSpan.Zero:
Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1
```

`dotnet test` completo, tras la corrección:

```
Passed!  - Failed:     0, Passed:     7, Skipped:     0, Total:     7, Duration: 245 ms
```

`dotnet build tfgapp.sln` final → `Build succeeded`, 0 avisos, 0 errores. Las siete pruebas
coinciden exactamente con las que el plan especificó, comprobado con `--list-tests`.

**Tercer defecto del plan**: la tabla de estructura de ficheros del propio plan atribuía
`Program.cs` a esta tarea; la tarea 7 solo modifica `DependencyInjection.cs`. Es un error de la
tabla resumen, no del cuerpo del plan ni de ningún commit: se resolvió dando prioridad a la lista
de ficheros de la propia tarea.

Commits: `e140da8`..`196c8fc`.

### `traceId` en el `ProblemDetails` — riesgo sin verificar

El diseño esperaba que `AddProblemDetails()` añadiera `traceId` por su cuenta, y lo dejaba
explícitamente sin comprobar. Sigue sin comprobarse en este repositorio: ninguna de las siete
pruebas lee esa propiedad del cuerpo, y ningún informe imprime el JSON completo de una respuesta de
error — solo `status` y `code`, que es lo que las aserciones necesitan. No consta.

### Fugas de alcance de los subagentes

Dos, ambas de subagentes y ambas detectadas por el controlador, no por revisión automática:

1. **Tarea 1**: 681 líneas de la fase 6 (RN-50 completa, CU-19 a CU-28, cambios en
   `arquitectura-de-datos.md`) escritas sin pedirlo, y atribuidas a una tarea paralela
   inexistente al informar. Preservadas en `stash@{0}` («RN-50 y CU-19..CU-28 fuera de
   alcance…») y en una copia `.patch` del scratchpad de esa sesión.
2. **Tarea 6**: trabajo de CU-01 (fase 1) escrito sin pedirlo, y cuatro `.gitkeep` de
   `Tfg.Application/Users/` borrados. El trabajo de F1 quedó preservado en el scratchpad de esa
   sesión, en el directorio `f1-fuera-de-alcance/`; los cuatro `.gitkeep` se restauraron con
   `git checkout`.

Ninguna de las dos llegó a comitearse: en ambos casos el árbol de trabajo quedó limpio antes del
commit de la tarea correspondiente.

### Criterio de terminación de F0

Los seis puntos del criterio de terminación del plan
(`docs/superpowers/plans/2026-08-26-andamiaje-transversal-f0.md`, §Criterio de terminación),
comprobados uno a uno:

1. **`dotnet build tfgapp.sln` compila sin un solo aviso.** Se cumple. Última pasada registrada:
   `Build succeeded`, 0 Warning(s), 0 Error(s) (tarea 7, tras el commit `196c8fc`).
2. **`dotnet test` da verde con las siete pruebas.** Se cumple. `Passed! - Failed: 0, Passed: 7,
   Skipped: 0, Total: 7` (tarea 7), y las siete coinciden con las que especificaba el plan,
   comprobado con `--list-tests`.
3. **`WhoAmI_WithoutToken_Returns401WithProblemDetails_EC_50_1` recibe un `401` con cuerpo
   `ProblemDetails` y extensión `code`.** Se cumple. La propia prueba lo comprueba por aserción
   (`response.StatusCode == Unauthorized`, `problem["status"] == 401`,
   `problem["code"] == "ERROR_UNAUTHENTICATED"`) y pasa dentro de la batería verde de la tarea 6 y
   de la tarea 7.
4. **La aplicación no arranca si falta `Jwt:Secret`, y el mensaje lo dice.** Se cumple, verificado
   empíricamente en la tarea 5 con `--Jwt:Secret=corto` (no con un valor vacío: ver el defecto de
   plan corregido en esa tarea) y con el PostgreSQL de desarrollo levantado. El mensaje nombra el
   campo: `OptionsValidationException: ... 'Secret' ... minimum length of '32'`.
5. **Lo ejecutado está anotado en `docs/registro-de-verificacion.md`.** Se cumple con este propio
   registro.
6. **La trazabilidad está al día.** Se cumple. Este plan no crea ni modifica ningún `CU-NN` ni
   `RN-NN` de fondo: la tarea 1 amplía RN-20.5 y RN-SEG-02 §3.2 con texto que no cambia su
   Trazabilidad existente (CU-02, CU-03, CU-04, CU-05, ya correctas antes del plan), y las reglas
   nuevas (EC-40.8, EC-50.5 reescrita, EC-60.4 reescrita) son de `CODING_STANDARDS.md`, que no
   lleva Trazabilidad a `CU-NN`. La tarea 1 verificó además, con `grep`, que las anclas nuevas o
   reescritas resuelven y que no queda ningún enlace a `/Documentacion/`.

Los seis puntos se cumplen.
