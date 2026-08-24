-- Verificación del esquema del catálogo y los precios.
-- Inserta datos de prueba, ejecuta la consulta del escaneo y deshace todo.
-- Uso: psql -h localhost -U tfg_app -d tfg -f Backend/scripts/verificacion-esquema.sql

BEGIN;

INSERT INTO sites (name, brand, catalog_url) VALUES
    ('Gadis en línea', 'Gadis',     'https://ejemplo.test/gadis'),
    ('Carrefour',      'Carrefour', 'https://ejemplo.test/carrefour');

INSERT INTO site_products
    (site_id, item_id, raw_name, brand, attributes, net_content, unit,
     match_status, last_seen_at, current_price, current_price_per_unit)
VALUES
    ((SELECT site_id FROM sites WHERE brand = 'Gadis'),
     (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
     'LECHE ENTERA GADIS BRIK 1L', 'Gadis',
     '{"grasa":"entera"}', 1, 'l', 1, now(), 0.89, 0.89),

    ((SELECT site_id FROM sites WHERE brand = 'Gadis'),
     (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
     'LECHE SIN LACTOSA GADIS BRIK 1L', 'Gadis',
     '{"lactosa":"sin"}', 1, 'l', 1, now(), 1.15, 1.15),

    ((SELECT site_id FROM sites WHERE brand = 'Gadis'),
     (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
     'LECHE DESNATADA SIN LACTOSA KAIKU BRIK 1L', 'Kaiku',
     '{"lactosa":"sin","grasa":"desnatada"}', 1, 'l', 1, now(), 1.29, 1.29),

    ((SELECT site_id FROM sites WHERE brand = 'Carrefour'),
     (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
     'LECHE SIN LACTOSA CARREFOUR PACK 6X1L', 'Carrefour',
     '{"lactosa":"sin"}', 6, 'l', 1, now(), 6.30, 1.05);

-- Los tres ítems de una lista imaginaria. En producción, el manejador pasa estas
-- tuplas ya partidas en restrictivos y relajables desde Tfg.Domain: la consulta
-- no consulta product_attributes.
WITH items_de_la_lista (list_item_id, item_id, restrictivos, relajables) AS (
    VALUES
        (1, (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
            '{"lactosa":"sin"}'::jsonb, '{}'::jsonb),
        (2, (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
            '{"lactosa":"sin"}'::jsonb, '{"grasa":"desnatada"}'::jsonb),
        (3, (SELECT item_id FROM catalog_items WHERE name = 'Leche'),
            '{}'::jsonb, '{}'::jsonb)
)
SELECT DISTINCT ON (i.list_item_id, sp.site_id)
       i.list_item_id,
       s.brand,
       sp.raw_name,
       sp.current_price,
       sp.current_price_per_unit,
       (SELECT count(*) FROM jsonb_each_text(i.relajables) r
        WHERE sp.attributes ->> r.key = r.value) AS coincidencias
FROM   items_de_la_lista i
JOIN   site_products sp ON sp.item_id = i.item_id
JOIN   sites s          ON s.site_id  = sp.site_id
WHERE  sp.match_status  = 1
  AND  sp.last_seen_at  > now() - interval '7 days'
  AND  sp.attributes   @> i.restrictivos
  AND  sp.current_price IS NOT NULL
ORDER BY i.list_item_id, sp.site_id,
         coincidencias DESC,
         sp.current_price_per_unit ASC NULLS LAST,
         sp.current_price ASC;

ROLLBACK;
