-- Verificación del esquema de planos, POIs, biblioteca y valoraciones.
-- Comprueba los UNIQUE, los CHECK, los borrados en cascada y el índice de
-- valoración contra datos de prueba. No deja rastro: termina en ROLLBACK.
--
-- Uso: psql -h localhost -U tfg_app -d tfg -w -f Backend/scripts/verificacion-planos.sql
--
-- OJO: los bloques 1, 2, 3, 5 y 6 esperan un error. Ejecutar SIN ON_ERROR_STOP.

BEGIN;

-- Dos usuarios: el autor de los planos y quien los importa y los vota.
CREATE TEMP TABLE fixture AS
WITH autor AS (
    INSERT INTO users (email, username, password_hash, is_verified)
    VALUES ('planos.autor@example.com', 'verificacion_autor',
            '$argon2id$v=19$m=19456,t=2,p=1$c2FsdGVkc2FsdGVk$aGFzaGVkaGFzaGVk', TRUE)
    RETURNING user_id
), lector AS (
    INSERT INTO users (email, username, password_hash, is_verified)
    VALUES ('planos.lector@example.com', 'verificacion_lector',
            '$argon2id$v=19$m=19456,t=2,p=1$c2FsdGVkc2FsdGVk$aGFzaGVkaGFzaGVk', TRUE)
    RETURNING user_id
), sitio AS (
    INSERT INTO sites (name, brand, catalog_url)
    VALUES ('Gadis en línea (planos)', 'GadisPlanos',
            'https://ejemplo.test/gadis-planos')
    RETURNING site_id
)
SELECT (SELECT user_id FROM autor)  AS autor,
       (SELECT user_id FROM lector) AS lector,
       (SELECT site_id FROM sitio)  AS sitio;

-- Un POI de Google Maps y un POI personalizado, sin place_id.
INSERT INTO pois (place_id, display_name, site_id, latitude, longitude,
                  full_address, city_locality, state_province, postal_code)
SELECT 'ChIJVerificacionPlanos001', 'Gadis Alfonso Molina', sitio,
       43.3402, -8.4012, 'Av. de Alfonso Molina, s/n, A Coruña',
       'A Coruña', 'A Coruña', '15006'
FROM fixture;

INSERT INTO pois (display_name, full_address, street_name, street_number,
                  city_locality, state_province, postal_code)
VALUES ('Tienda del barrio', 'Rúa Falsa 12-14, Vitoria-Gasteiz',
        'Rúa Falsa', '12-14', 'Vitoria-Gasteiz', 'Araba/Álava', '01001');

-- Dos planos del autor: uno publicado y un borrador que nunca se guardó.
INSERT INTO layouts (owner_id, name, description, layout, grid_cols, grid_rows,
                     creation_date, update_date, is_active, is_published)
SELECT autor, 'Gadis Alfonso Molina — planta baja', 'Escrito por el autor',
       '[{"id":1,"posx":0,"posy":0,"width":1,"height":1}]'::jsonb, 12, 8,
       now(), now(), TRUE, TRUE
FROM fixture;

INSERT INTO layouts (owner_id, creation_date, update_date)
SELECT autor, now() - INTERVAL '2 days', now() - INTERVAL '2 days' FROM fixture;

CREATE TEMP TABLE ids AS
SELECT (SELECT layout_id FROM layouts WHERE is_published) AS publicado,
       (SELECT layout_id FROM layouts WHERE NOT is_active) AS borrador,
       (SELECT poi_id FROM pois WHERE place_id IS NOT NULL) AS poi_maps,
       (SELECT poi_id FROM pois WHERE place_id IS NULL)     AS poi_propio;

-- El autor tiene su plano en la biblioteca desde que lo creó; el lector lo importa.
INSERT INTO user_layouts (user_id, layout_id, saved_at)
SELECT f.autor, i.publicado, now() FROM fixture f, ids i;
INSERT INTO user_layouts (user_id, layout_id, saved_at)
SELECT f.autor, i.borrador, now() FROM fixture f, ids i;
INSERT INTO user_layouts (user_id, layout_id, saved_at)
SELECT f.lector, i.publicado, now() FROM fixture f, ids i;

-- El plano publicado se vincula a los dos POIs.
INSERT INTO poi_layouts (layout_id, poi_id, linked_at)
SELECT publicado, poi_maps, now() FROM ids;
INSERT INTO poi_layouts (layout_id, poi_id, linked_at)
SELECT publicado, poi_propio, now() FROM ids;

-- El lector vota la vinculación al POI de Maps. RN-40.2: contador en la misma
-- transacción que el voto.
INSERT INTO upvotes (user_id, poi_layout_id, created_at)
SELECT f.lector, pl.poi_layout_id, now()
FROM fixture f, ids i
JOIN poi_layouts pl ON pl.layout_id = i.publicado AND pl.poi_id = i.poi_maps;

UPDATE poi_layouts SET num_upvotes = num_upvotes + 1
WHERE poi_layout_id = (SELECT pl.poi_layout_id FROM ids i
                       JOIN poi_layouts pl ON pl.layout_id = i.publicado
                                          AND pl.poi_id = i.poi_maps);

\echo '== 1. UNIQUE de pois.place_id: se espera ERROR duplicate key =='
SAVEPOINT antes_place_id;
INSERT INTO pois (place_id, display_name, full_address)
VALUES ('ChIJVerificacionPlanos001', 'El mismo local otra vez', 'Otra dirección');
ROLLBACK TO SAVEPOINT antes_place_id;

\echo '== 1b. Varios POIs sin place_id conviven: se espera INSERT 0 1 =='
INSERT INTO pois (display_name, full_address)
VALUES ('Segundo POI personalizado', 'Rúa Falsa 3 bis, Vigo');

\echo '== 2. CHECK sin place_id y sin full_address: se espera ERROR ck_pois_place_id_or_address =='
SAVEPOINT antes_vacio;
INSERT INTO pois (display_name) VALUES ('POI sin manera de localizarlo');
ROLLBACK TO SAVEPOINT antes_vacio;

\echo '== 3. CHECK de media coordenada: se espera ERROR ck_pois_coordinates_complete =='
SAVEPOINT antes_media_coordenada;
INSERT INTO pois (display_name, full_address, latitude)
VALUES ('POI con media coordenada', 'Rúa Falsa 1', 43.36);
ROLLBACK TO SAVEPOINT antes_media_coordenada;

\echo '== 4. postal_code conserva el cero inicial: se esperan 01001 y 15006, longitud 5 =='
SELECT postal_code, length(postal_code) AS longitud
FROM pois WHERE postal_code IN ('01001', '15006') ORDER BY postal_code;

\echo '== 5. UNIQUE de poi_layouts (layout_id, poi_id): se espera ERROR duplicate key =='
SAVEPOINT antes_vinculacion;
INSERT INTO poi_layouts (layout_id, poi_id, linked_at)
SELECT publicado, poi_maps, now() FROM ids;
ROLLBACK TO SAVEPOINT antes_vinculacion;

\echo '== 6. CHECK de contador negativo: se espera ERROR ck_poi_layouts_num_upvotes_non_negative =='
SAVEPOINT antes_contador;
UPDATE poi_layouts SET num_upvotes = -1
WHERE poi_layout_id = (SELECT min(poi_layout_id) FROM poi_layouts);
ROLLBACK TO SAVEPOINT antes_contador;

\echo '== 7. Query de purga (RN-30.3): se espera una fila, el borrador =='
SELECT layout_id, is_active FROM layouts
WHERE NOT is_active AND creation_date < now() - INTERVAL '1 day';

\echo '== 8. Borrado de cuenta del lector: se esperan 0 upvotes, 0 referencias y contador 0 =='
-- RN-70.2: los upvotes se borran ANTES que el usuario, decrementando en bloque.
UPDATE poi_layouts pl
   SET num_upvotes = pl.num_upvotes - d.c
  FROM (SELECT poi_layout_id, COUNT(*) AS c
          FROM upvotes WHERE user_id = (SELECT lector FROM fixture)
         GROUP BY poi_layout_id) d
 WHERE pl.poi_layout_id = d.poi_layout_id;
DELETE FROM upvotes WHERE user_id = (SELECT lector FROM fixture);
DELETE FROM users WHERE user_id = (SELECT lector FROM fixture);

SELECT (SELECT count(*) FROM upvotes) AS upvotes,
       (SELECT count(*) FROM user_layouts
         WHERE user_id = (SELECT lector FROM fixture)) AS referencias,
       (SELECT max(num_upvotes) FROM poi_layouts) AS contador_maximo;

\echo '== 9. Borrado de cuenta del autor: SET NULL en owner_id, CASCADE en user_layouts =='
DELETE FROM users WHERE user_id = (SELECT autor FROM fixture);

SELECT (SELECT count(*) FROM layouts WHERE owner_id IS NULL) AS planos_anonimizados,
       (SELECT count(*) FROM user_layouts) AS referencias,
       (SELECT count(*) FROM poi_layouts) AS vinculaciones;

\echo '== 9b. Nuevo votante y upvote sobre el plano publicado, antes de borrarlo =='
-- El bloque 8 borró el upvote del lector y el bloque 9 borró al autor: en este
-- punto la tabla upvotes está vacía y no queda ningún usuario vivo. Para que el
-- bloque 10 demuestre RN-70.5 (la cascada layouts -> poi_layouts -> upvotes)
-- hace falta un usuario vivo y un voto sobre una vinculación que ese bloque va
-- a borrar.
INSERT INTO users (email, username, password_hash, is_verified)
VALUES ('planos.votante@example.com', 'verificacion_votante',
        '$argon2id$v=19$m=19456,t=2,p=1$c2FsdGVkc2FsdGVk$aGFzaGVkaGFzaGVk', TRUE);

INSERT INTO upvotes (user_id, poi_layout_id, created_at)
SELECT (SELECT user_id FROM users WHERE username = 'verificacion_votante'),
       pl.poi_layout_id, now()
FROM ids i
JOIN poi_layouts pl ON pl.layout_id = i.publicado AND pl.poi_id = i.poi_maps;

\echo '== 10. Borrar un plano arrastra vinculaciones y upvotes: se esperan 0 y 0 =='
DELETE FROM layouts WHERE layout_id = (SELECT publicado FROM ids);
SELECT (SELECT count(*) FROM poi_layouts) AS vinculaciones,
       (SELECT count(*) FROM upvotes)     AS upvotes;

\echo '== 11. SET NULL de la autorreferencia: se espera forked_from_layout_id = NULL =='
INSERT INTO layouts (name, creation_date, update_date, is_active)
VALUES ('Original que se va a borrar', now(), now(), TRUE);
INSERT INTO layouts (name, creation_date, update_date, is_active, forked_from_layout_id)
VALUES ('Copia', now(), now(), TRUE,
        (SELECT layout_id FROM layouts WHERE name = 'Original que se va a borrar'));
DELETE FROM layouts WHERE name = 'Original que se va a borrar';
SELECT name, forked_from_layout_id FROM layouts WHERE name = 'Copia';

\echo '== 11b. Volumen sintético para el bloque 12: planos, POIs y vinculaciones =='
-- El bloque 10 borró el plano publicado y con él sus dos únicas vinculaciones:
-- poi_layouts queda vacía. Sin filas, ANALYZE no le da al planificador ninguna
-- cardinalidad real que usar. Aquí se generan por generate_series un puñado de
-- POIs y unos cuantos cientos de planos, y se cruzan para poblar poi_layouts
-- con unos cuantos miles de filas repartidas entre pocos poi_id.
CREATE TEMP TABLE volumen AS
WITH synth_layouts AS (
    INSERT INTO layouts (name, creation_date, update_date, is_active)
    SELECT 'Plano sintético ' || g, now(), now(), TRUE
    FROM generate_series(1, 400) AS g
    RETURNING layout_id
), synth_pois AS (
    INSERT INTO pois (display_name, full_address)
    SELECT 'POI sintético ' || g, 'Dirección sintética ' || g
    FROM generate_series(1, 8) AS g
    RETURNING poi_id
), inserted AS (
    INSERT INTO poi_layouts (layout_id, poi_id, num_upvotes, linked_at)
    SELECT l.layout_id, p.poi_id, (l.layout_id * 37 + p.poi_id * 17) % 100, now()
    FROM synth_layouts l CROSS JOIN synth_pois p
    RETURNING poi_layout_id, poi_id
)
SELECT (SELECT count(*) FROM synth_layouts)  AS planos,
       (SELECT count(*) FROM synth_pois)     AS pois,
       (SELECT count(*) FROM inserted)       AS vinculaciones,
       (SELECT poi_id FROM inserted LIMIT 1) AS poi_muestra;

SELECT planos, pois, vinculaciones, poi_muestra FROM volumen;

-- Con la tabla ya poblada, ANALYZE le da al planificador su cardinalidad real
-- en vez de las estadísticas por defecto de una tabla nunca analizada.
ANALYZE poi_layouts;

\echo '== 12. El índice (poi_id, num_upvotes DESC) sirve la Query 1 documentada =='
-- poi_muestra tiene 400 de las 3200 filas de poi_layouts (uno de los 8 poi_id
-- sintéticos). Es la Query 1 de arquitectura-de-datos.md: JOIN con layouts por
-- layout_id, filtrando por is_published, sin forzar enable_seqscan. Sin
-- ningún plano publicado en esta fixture, el JOIN puede hacer que el
-- planificador prefiera un Hash Join con un Sort explícito en vez del Index
-- Scan sin Sort que da el mismo filtro sobre poi_layouts en solitario: el
-- resultado real, sea cual sea, se deja tal cual en el registro.
EXPLAIN (COSTS OFF)
SELECT pl.poi_layout_id, pl.layout_id, l.name, pl.num_upvotes
FROM poi_layouts pl
JOIN layouts l ON l.layout_id = pl.layout_id
WHERE pl.poi_id = (SELECT poi_muestra FROM volumen) AND l.is_published
ORDER BY pl.num_upvotes DESC;

ROLLBACK;
