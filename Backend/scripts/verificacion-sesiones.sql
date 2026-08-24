-- Verificación del esquema de sesiones y tokens de refresco.
-- Ejecuta las cinco queries no-CRUD del diseño contra datos de prueba.
-- No deja rastro en la base de datos: termina en ROLLBACK.
--
-- OJO: el bloque del índice UNIQUE espera un error. Ejecutar SIN ON_ERROR_STOP.

BEGIN;

-- Un usuario con tres familias: portátil, móvil y tablet.
CREATE TEMP TABLE fixture AS
WITH u AS (
    INSERT INTO users (email, username, password_hash, is_verified)
    VALUES ('sesiones@example.com', 'verificacion_sesiones',
            '$argon2id$v=19$m=19456,t=2,p=1$c2FsdGVkc2FsdGVk$aGFzaGVkaGFzaGVk', TRUE)
    RETURNING user_id
), portatil AS (
    INSERT INTO sessions (user_id, created_at, absolute_expires_at)
    SELECT user_id, now(), now() + INTERVAL '30 days' FROM u
    RETURNING session_id
), movil AS (
    INSERT INTO sessions (user_id, created_at, absolute_expires_at)
    SELECT user_id, now(), now() + INTERVAL '30 days' FROM u
    RETURNING session_id
), tablet AS (
    INSERT INTO sessions (user_id, created_at, absolute_expires_at)
    SELECT user_id, now(), now() + INTERVAL '30 days' FROM u
    RETURNING session_id
)
SELECT (SELECT user_id FROM u)         AS user_id,
       (SELECT session_id FROM portatil) AS portatil,
       (SELECT session_id FROM movil)    AS movil,
       (SELECT session_id FROM tablet)   AS tablet;

-- El primer token del portátil. El LEAST es el recorte de RN-20.3: 7 días, pero nunca
-- más allá del tope absoluto de la familia.
INSERT INTO refresh_tokens (session_id, token_hash, created_at, expires_at)
SELECT f.portatil,
       encode(sha256('secreto-portatil-1'::bytea), 'hex'),
       now(),
       LEAST(now() + INTERVAL '7 days', s.absolute_expires_at)
FROM fixture f JOIN sessions s ON s.session_id = f.portatil;

\echo '== 1. Longitud del hash: se espera 64 =='
SELECT length(token_hash) AS longitud FROM refresh_tokens;

\echo '== 2. Query 1, canjear: se espera una fila con es_valido = t =='
SELECT s.user_id, s.session_id, rt.token_id,
       (rt.used_at IS NULL
        AND rt.expires_at > now()
        AND s.revoked_at IS NULL
        AND s.absolute_expires_at > now()) AS es_valido
FROM refresh_tokens rt
JOIN sessions s ON s.session_id = rt.session_id
WHERE rt.token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex');

\echo '== 3. Query 2, marcar canjeado: se espera UPDATE 1 =='
UPDATE refresh_tokens SET used_at = now()
WHERE token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex')
  AND used_at IS NULL;

\echo '== 4. El mismo canje otra vez: se espera UPDATE 0 (dos pestañas a la vez) =='
UPDATE refresh_tokens SET used_at = now()
WHERE token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex')
  AND used_at IS NULL;

\echo '== 5. Detección de reuso: se espera es_reuso = t =='
SELECT rt.token_id, (rt.used_at IS NOT NULL) AS es_reuso
FROM refresh_tokens rt
WHERE rt.token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex');

\echo '== 6. Índice UNIQUE: se espera ERROR duplicate key =='
SAVEPOINT antes_del_duplicado;
INSERT INTO refresh_tokens (session_id, token_hash, created_at, expires_at)
SELECT portatil, encode(sha256('secreto-portatil-1'::bytea), 'hex'),
       now(), now() + INTERVAL '7 days'
FROM fixture;
ROLLBACK TO SAVEPOINT antes_del_duplicado;

\echo '== 7. Query 3, revocar la familia por reuso: se espera UPDATE 1 =='
UPDATE sessions SET revoked_at = now(), revoked_reason = 1
WHERE session_id = (SELECT portatil FROM fixture) AND revoked_at IS NULL;

\echo '== 8. La familia revocada ya no admite canje: se espera es_valido = f =='
SELECT rt.token_id,
       (rt.used_at IS NULL
        AND rt.expires_at > now()
        AND s.revoked_at IS NULL
        AND s.absolute_expires_at > now()) AS es_valido
FROM refresh_tokens rt
JOIN sessions s ON s.session_id = rt.session_id
WHERE rt.token_hash = encode(sha256('secreto-portatil-1'::bytea), 'hex');

\echo '== 9. Query 4, cambio de contraseña desde el movil: se espera UPDATE 1 =='
-- Solo la tablet cambia: el portátil ya estaba revocado por reuso y la condición
-- revoked_at IS NULL impide que el motivo 2 pise al motivo 1.
UPDATE sessions SET revoked_at = now(), revoked_reason = 2
WHERE user_id = (SELECT user_id FROM fixture)
  AND session_id <> (SELECT movil FROM fixture)
  AND revoked_at IS NULL;

\echo '== 10. Alcance de cada motivo: portatil=1, tablet=2, movil=NULL =='
SELECT CASE s.session_id
           WHEN f.portatil THEN 'portatil'
           WHEN f.movil    THEN 'movil'
           ELSE 'tablet'
       END AS dispositivo,
       s.revoked_reason
FROM sessions s CROSS JOIN fixture f
WHERE s.user_id = f.user_id
ORDER BY s.session_id;

-- Dos familias que la purga sí debe llevarse: una caducada y una revocada hace 8 días.
INSERT INTO sessions (user_id, created_at, absolute_expires_at)
SELECT user_id, now() - INTERVAL '31 days', now() - INTERVAL '1 day' FROM fixture;

INSERT INTO sessions (user_id, created_at, absolute_expires_at, revoked_at, revoked_reason)
SELECT user_id, now() - INTERVAL '10 days', now() + INTERVAL '20 days',
       now() - INTERVAL '8 days', 0
FROM fixture;

\echo '== 11. Query 5, purga: se espera DELETE 2 =='
DELETE FROM sessions
WHERE absolute_expires_at < now() OR revoked_at < now() - INTERVAL '7 days';

\echo '== 12. Quedan las tres familias recientes: se espera 3 =='
SELECT count(*) AS familias FROM sessions WHERE user_id = (SELECT user_id FROM fixture);

\echo '== 13. CASCADE al borrar la cuenta: se esperan 0 sesiones y 0 tokens =='
DELETE FROM users WHERE user_id = (SELECT user_id FROM fixture);
SELECT (SELECT count(*) FROM sessions WHERE user_id = (SELECT user_id FROM fixture)) AS sesiones,
       (SELECT count(*) FROM refresh_tokens) AS tokens;

ROLLBACK;
