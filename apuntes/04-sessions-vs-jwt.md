# 04 — Si el JWT es stateless y ya hay `refresh_tokens`, ¿para qué `sessions`?

> Reglas implicadas: RN-20.3 (emisión), RN-20.4 (rotación y reuso), RN-20.5 (revocación),
> RN-SEG-02 (generación y almacenamiento del secreto).
> Entidades: `Tfg.Domain/Sessions/Session.cs`, `RefreshToken.cs`, `SessionRevocationReason.cs`.

La pregunta es buena y la intuición que la genera es correcta: si el JWT se verifica por firma sin
tocar la base de datos, y ya existe una tabla para poder revocar el token de refresco, la tabla
`sessions` parece redundante.

No lo es, y la respuesta corta es esta:

> **`refresh_tokens` guarda *eslabones*. `sessions` guarda la *cadena*.**
> Sin una fila que represente la cadena entera, hay tres cosas de RN-20 que no se pueden expresar:
> el tope absoluto de 30 días, la revocación de un inicio de sesión completo, y la frase
> «todas las sesiones **menos esta**».

El resto del documento desarrolla esas tres.

---

## 1. Primero, las tres piezas

Se confunden con facilidad porque las tres son «tokens» en el habla corriente. En este sistema son
tres cosas muy distintas:

| | **JWT de acceso** | **Token de refresco** | **Sesión (familia)** |
|---|---|---|---|
| ¿Se guarda en BBDD? | **No** | Sí, **hasheado** (`token_hash`) | Sí (fila en `sessions`) |
| ¿Cómo se valida? | Verificando la firma, sin tocar la BBDD | Buscando su hash en la tabla | — |
| Vida | 15 minutos | 7 días, recortado al tope de su familia | 30 días absolutos |
| ¿Cuántos por inicio de sesión? | Muchos (uno cada 15 min) | Muchos (uno por rotación) | **Exactamente uno** |
| ¿Se puede revocar? | **No.** Vale hasta caducar | Sí (`used_at`) | Sí (`revoked_at`) |
| Viaja en | `Authorization: Bearer ...` | El cuerpo de la petición de refresco | No viaja |

Y la relación entre ellas:

```text
  users
    │ 1
    │
    │ N          «un inicio de sesión = una fila»
  sessions ──────────────────────────────────────────┐
    │ 1          session_id                          │  El móvil y el portátil
    │            created_at                          │  del mismo usuario son
    │            absolute_expires_at   ← tope 30 d   │  DOS filas distintas
    │            revoked_at            ← revocación  │  (RN-20.3, condición 5)
    │            revoked_reason        ← el porqué   │
    │ N                                              │
  refresh_tokens ───────────────────────────────────┘
                 token_id
                 session_id      ← el eslabón sabe a qué cadena pertenece
                 token_hash      ← SHA-256, nunca el secreto (RN-SEG-02)
                 created_at
                 expires_at      ← 7 d, RECORTADO al tope de la familia
                 used_at         ← el canje. Todo el mecanismo antirreuso
```

Y el JWT de acceso **no está en el diagrama**, porque no está en la base de datos. Ese es
literalmente el punto de que sea *stateless*.

---

## 2. Repaso: ¿por qué hay dos tokens?

Antes de justificar `sessions` conviene tener claro por qué no basta con el JWT solo.

Un JWT es un papel autofirmado. El servidor lo emite, lo firma con su secreto, y a partir de ahí
puede validarlo **sin consultar nada**: recalcula la firma y compara. Rápido y escalable. Pero tiene
un corolario incómodo:

> **Un JWT emitido no se puede anular.** No hay ningún sitio donde apuntar «este ya no vale», porque
> validarlo no consulta ningún sitio.

Eso choca de frente con requisitos elementales: cerrar sesión (CU-03), borrar la cuenta (CU-05),
echar a quien robó tu contraseña (CU-04). Las dos salidas posibles son:

| Salida | Coste |
|---|---|
| Consultar una lista negra en cada petición | Se pierde todo el beneficio del JWT: vuelves a tocar la BBDD en cada llamada |
| **Hacer el JWT muy corto de vida** | La revocación tarda como mucho lo que dura el token |

El proyecto elige la segunda: **15 minutos**. Y como nadie va a volver a escribir su contraseña cada
quince minutos, hace falta algo que permita obtener un JWT nuevo sin credenciales. Ese algo es el
token de refresco, que **sí** se guarda y **sí** se puede anular.

La consecuencia se asume por escrito en RN-20.5: *«un JWT de acceso ya emitido sigue siendo válido
hasta caducar, se haya revocado su sesión o no. Es una ventana de hasta 15 minutos»*. Es una decisión
consciente, no un descuido, y está documentada como límite conocido.

---

## 3. Ahora sí: los cuatro trabajos que solo puede hacer `sessions`

### 3.1 La rotación convierte un token en una cadena

RN-20.4 dice que cada canje **consume** el token y emite un sucesor. Un inicio de sesión que dure
tres semanas no produce un token de refresco: produce una sucesión de ellos.

```text
  Lunes 10:00   login  ────────►  T1        (expira +7 d)
  Lunes 10:15   canje  ─ T1 ────►  T2        T1.used_at = 10:15
  Lunes 10:30   canje  ─ T2 ────►  T3        T2.used_at = 10:30
  Lunes 10:45   canje  ─ T3 ────►  T4        T3.used_at = 10:45
                        ...
  (unos 96 canjes al día si la aplicación está abierta)
```

Ahora la pregunta operativa: **el usuario pulsa «cerrar sesión». ¿Qué revocas?**

Revocar solo T4, el vigente, no basta como modelo mental: los anteriores ya están consumidos, sí,
pero la pregunta correcta no es «qué token anulo», sino **«qué relación entre todos ellos me permite
tratarlos como una unidad»**. Y esa relación necesita un nombre. Ese nombre es `session_id`.

> **La alternativa sin tabla `sessions`, y por qué se descarta**
> Podrías poner una columna `family_id` (un GUID) en `refresh_tokens` y prescindir de la tabla
> padre. Los tokens de una cadena compartirían el GUID. Pero entonces, ¿dónde vive `revoked_at` de
> la familia? Solo cabe en cada fila, así que revocar exige un `UPDATE` sobre las N filas de la
> cadena. ¿Y `absolute_expires_at`? Habría que copiarlo en cada sucesor, con el riesgo de que un
> fallo en la copia lo desplace hacia adelante y produzca la sesión eterna que la regla quiere
> impedir.
>
> Dicho en el vocabulario de bases de datos: los atributos de la familia dependen de la familia, no
> del token. Sacarlos a su propia tabla **es** normalizar. `sessions` no es una tabla extra: es la
> tabla que ya estaba implícita.

### 3.2 El tope absoluto tiene que vivir en algo que no rote

RN-20.3 fija dos plazos distintos y esa distinción es el corazón del asunto:

- el token de refresco caduca a los **7 días** — plazo **deslizante**, se renueva en cada canje;
- la sesión caduca a los **30 días** — plazo **absoluto**, contado desde el login y jamás renovado.

Si el tope de 30 días viviera en el token, cada rotación lo recalcularía y **la sesión sería
infinita**: bastaría con abrir la aplicación una vez por semana para no reautenticarse nunca. El tope
solo funciona si vive en algo que **no se toca en cada rotación**. La fila de `sessions` es
exactamente ese algo: se escribe una vez, en el login, y nunca más.

De ahí el **recorte** de la condición 3 de RN-20.3, que es la pieza que une los dos plazos:

```text
expires_at del token = mín( ahora + 7 días , session.absolute_expires_at )
```

```text
 día 0                                              día 23  25    30
   │                                                   │     │     │
   ├──── sesión: absolute_expires_at ──────────────────┼─────┼─────┤ ✂ TOPE
   │                                                   │     │     │
   T1 ──7d──▶ T2 ──7d──▶ T3 ──7d──▶ ...                │     │     │
                                                   T_n ├─7d─▶│     │
                                                       │  recorte ─┘
                                                  T_n+1├───────────┤
                                                        solo 5 días
```

El comentario de `RefreshToken.ExpiresAt` en el código lo resume: *«Un token nunca sobrevive a su
familia»*. Y el de `Session.AbsoluteExpiresAt` explica por qué el valor se materializa en una columna
en vez de calcularse al vuelo: *«para que un cambio de política no altere retroactivamente las
sesiones ya abiertas»*. Si mañana el tope pasa de 30 a 15 días, las sesiones ya abiertas conservan el
suyo; si fuera un cálculo, todas se acortarían de golpe y echarías a todo el mundo sin querer.

### 3.3 La detección de reuso necesita un radio de explosión

Este es el trabajo más importante de la tabla. Sigue el escenario de RN-20.4.

**Situación normal:**

```text
  Cliente                             Servidor
    │  refresh(T3)                        │
    ├────────────────────────────────────►│  T3: ¿existe? ✓  ¿used_at NULL? ✓
    │                                     │      ¿no ha caducado? ✓
    │                                     │      ¿familia viva? ✓
    │  ◄──────────────────────────────────┤  T3.used_at = ahora, emite T4
    │        JWT nuevo + secreto de T4     │
```

**Robo.** Un atacante consigue el secreto de T3 (extensión maliciosa, XSS, portátil abierto). Ahora
el mismo secreto está en dos manos y **el servidor no puede distinguirlas**: llegan dos peticiones
idénticas, con el mismo secreto, y ninguna trae nada que diga cuál es la legítima.

```text
  10:15  atacante   refresh(T3) ──►  ✓ válido.  T3.used_at = 10:15.  emite T4'
  10:30  usuario    refresh(T3) ──►  ✗ T3 existe, pero used_at YA NO ES NULL
                                       ▲
                                       └── ESTO es la señal de robo
```

Un token de refresco **se canjea exactamente una vez**. Que se presente dos veces significa que
existen dos copias, y da igual cuál de las dos llegó segunda: **la cadena está comprometida**.

La respuesta de la regla es revocar la familia entera con el motivo `ReuseDetected`, echando a los
dos y obligando a reautenticarse. Y para eso hay que poder decir «esta familia», que es justo el
`session_id`. Con la tabla, es **una sola sentencia**:

```sql
UPDATE sessions
   SET revoked_at = now(), revoked_reason = 1   -- ReuseDetected
 WHERE session_id = @sid AND revoked_at IS NULL;
```

Y a partir de ahí la condición 4 de RN-20.4 (*«su sesión tiene `revoked_at` NULL»*) hace fallar el
canje de **todos** los tokens de la cadena, tanto T4' como cualquier sucesor, sin necesidad de
tocarlos uno a uno. Una fila revocada apaga la cadena completa.

> **Por qué `used_at` marca en lugar de borrar**
> El comentario de la entidad lo dice: *«borrarlos destruiría la evidencia que hace posible detectar
> el reuso, porque un token borrado y uno que nunca existió son indistinguibles»*. Si borraras el
> token al canjearlo, la segunda presentación de T3 fallaría la condición 1 («no existe») y se
> trataría como un token inválido cualquiera. El robo pasaría inadvertido. **La evidencia del delito
> es la fila consumida.**

> **Por qué la respuesta de error es la misma en todos los casos**
> RN-20.4 insiste: si falla la condición 1, la 3 o la 4, siempre `ERROR_REFRESH_FAILED`, sin
> distinguir el motivo. Distinguirlos convertiría el endpoint en un oráculo: un atacante podría
> averiguar si un token existe según el mensaje que recibe. Es la misma razón por la que RN-20.2
> devuelve `ERROR_LOGIN_FAILED` tanto si el correo no existe como si la contraseña es incorrecta:
> el error no debe filtrar qué correos están registrados.

> **Por qué el marcado va condicionado y en una sola sentencia**
> `SET used_at = now() WHERE token_id = @id AND used_at IS NULL` en una única sentencia hace atómico
> el canje: de dos peticiones simultáneas del mismo cliente (la SPA abierta en dos pestañas), solo
> una afecta a una fila y solo una emite sucesor. Si primero leyeras y luego escribieras en dos
> viajes, las dos verían `used_at` a NULL y emitirías **dos cadenas divergentes**. Cómo se escribe
> esto con EF Core está en el ejemplo D de `05-estructura-y-clases.md`.

### 3.4 «Todas las sesiones menos esta» es imposible sin identificar «esta»

Y aquí está el argumento que cierra la cuestión. RN-20.5 define tres motivos de revocación con
**tres alcances distintos**:

```text
  Estado inicial — el usuario tiene tres sesiones abiertas
  ┌──────────┐  ┌──────────┐  ┌──────────┐
  │ S1 móvil │  │ S2 port. │  │ S3 tablet│
  └──────────┘  └──────────┘  └──────────┘

  ① Logout desde el portátil  (motivo 0)
  ┌──────────┐  ┌──────────┐  ┌──────────┐
  │ S1 móvil │  │ S2 ✗REVOC│  │ S3 tablet│    solo la suya
  └──────────┘  └──────────┘  └──────────┘

  ② Reuso detectado en el móvil  (motivo 1)
  ┌──────────┐  ┌──────────┐  ┌──────────┐
  │ S1 ✗REVOC│  │ S2 port. │  │ S3 tablet│    solo la comprometida
  └──────────┘  └──────────┘  └──────────┘

  ③ Cambio de contraseña desde el portátil  (motivo 2)
  ┌──────────┐  ┌──────────┐  ┌──────────┐
  │ S1 ✗REVOC│  │ S2 port. │  │ S3 ✗REVOC│    todas MENOS la actual
  └──────────┘  └──────────┘  └──────────┘
```

Léelo con atención, porque los tres alcances requieren cosas distintas:

- El caso ① exige distinguir **una** sesión de las demás del mismo usuario. Sin `session_id` solo
  podrías revocar por usuario, y cerrar sesión en el portátil te la cerraría también en el móvil. La
  regla lo prohíbe explícitamente: *«Cerrar sesión en el portátil no debe cerrarla en el móvil»*.
- El caso ③ exige poder escribir literalmente **«todas menos esta»**. Y «esta» solo se puede nombrar
  si tiene identidad propia. En SQL:

```sql
UPDATE sessions
   SET revoked_at = now(), revoked_reason = 2       -- PasswordChanged
 WHERE user_id = @uid
   AND session_id <> @sesionActual                  -- ⚠️ ESTO
   AND revoked_at IS NULL;                          -- condición 4: no pisar
```

Quita la línea marcada y el caso de uso se rompe: CU-04 termina llevando al usuario a su perfil y
mostrándole un mensaje de éxito (pasos 9 y 10), lo cual es imposible si acabas de cerrarle la sesión
desde la que estaba operando. La regla lo justifica: quien cambia la contraseña ya demostró conocer
la anterior en el paso 7, así que no hay motivo para echarle a él; el objetivo es echar a quien
tuviera la contraseña vieja.

Fíjate también en el `AND revoked_at IS NULL` final: es la condición 4 de RN-20.5, *«una revocación
no pisa a otra»*. Si una sesión ya estaba revocada por `ReuseDetected`, un `PasswordChanged`
posterior no debe reescribir el motivo: perderías la información de que allí hubo un robo.

---

## 4. Entonces, ¿qué es exactamente el `session_id`?

Con todo lo anterior, la definición precisa:

> **`session_id` es la identidad de un inicio de sesión**, entendido como el periodo completo que va
> desde que escribes la contraseña hasta que cierras sesión, se detecta un robo o se agotan los 30
> días — con independencia de cuántos tokens de refresco se hayan emitido por el camino.

Es la respuesta a la pregunta *«¿cuáles de todos estos tokens pertenecen al mismo acto de
autenticarse?»*, y esa pregunta no la puede responder ningún token por sí solo.

Tres precisiones sobre lo que **no** es:

- **No es un identificador de la petición.** No sirve para trazas ni para logs de acceso; para eso
  está el `TraceIdentifier` de ASP.NET Core.
- **No sustituye al JWT.** El JWT sigue validándose por firma, sin tocar la BBDD, en las peticiones
  normales. `sessions` solo se consulta en el canje del token de refresco, es decir, una vez cada 15
  minutos y no en cada llamada a la API.
- **No guarda metadatos del dispositivo.** RN-20.3 lo descarta explícitamente: ni IP ni *user-agent*.
  Sin una pantalla de «sesiones activas» que los muestre no los usa nadie, y la IP es un dato
  personal que entraría en el ámbito de RN-70. Es una aplicación limpia de EC-80.5 y de YAGNI: no se
  guarda lo que nadie va a leer.

### La analogía, si ayuda

- El **JWT de acceso** es una entrada de cine ya sellada. El acomodador mira el sello y te deja
  pasar; no llama a taquilla. Rápido — y por eso mismo, imposible de anular una vez impresa.
- El **token de refresco** es el resguardo con el que vuelves a taquilla a por la entrada siguiente.
  Taquilla sí consulta su libro y sí puede negarse.
- La **sesión** es la línea del libro de taquilla que dice *«este cliente tiene abono, válido hasta
  el 30 de septiembre»*. Tacha esa línea y todos los resguardos futuros dejan de valer a la vez, sin
  ir persiguiéndolos uno a uno.

---

## 5. Una decisión que todavía no está tomada

Al implementar CU-03 y CU-04 te vas a topar con esto, así que conviene verlo venir. El comentario de
la entidad dice que `SessionId` **«no se expone al cliente»**. Pero:

- CU-03 (cierre de sesión) revoca *la familia desde la que se pide*;
- CU-04 (cambio de contraseña) revoca *todas menos la actual*.

En ambos casos el servidor tiene que saber **cuál es la sesión actual**, y hoy no hay nada
especificado que se lo diga. Las dos vías posibles:

| Vía | Cómo funciona | A favor | En contra |
|---|---|---|---|
| **A. El cliente envía el secreto del token de refresco** en la petición de logout / cambio de contraseña | El servidor lo hashea, busca la fila en `refresh_tokens` y obtiene su `session_id` | `session_id` sigue sin salir del servidor, tal como dice la entidad | Obliga a que el cambio de contraseña maneje el token de refresco. **EC-40.7** dice que el refresco vive *solo* en `lib/api-client.ts`, y esto lo sacaría de ahí |
| **B. El JWT lleva un claim `sid`** | El manejador lo lee de `HttpContext.User` | Nada extra que enviar; el JWT ya viaja en cada petición | Un JWT es *base64*, no cifrado: el cliente puede leer el `sid`. Contradice la letra de «no se expone», aunque un identificador entero opaco no revela gran cosa |

**No la resuelvo aquí, y no debería resolverla el código.** Es exactamente el supuesto de **EC-70.3**:
*si el código necesita una regla que no existe, se añade antes a `logica-de-negocio.md` con su
trazabilidad, y después se implementa*. Lo que corresponde es añadir una condición a RN-20.5 que
diga cómo se identifica la sesión actual, y enlazarla desde CU-03 y CU-04.

Anótalo como pendiente de diseño antes de tocar CU-03.

---

## 6. Autocomprobación

**1. Cierras sesión en el portátil. Treinta segundos después, con el JWT que ya tenías, haces una
petición a `GET /api/biblioteca`. ¿Funciona?**

<details><summary>Respuesta</summary>

**Sí, y es correcto.** El JWT se valida por firma, sin consultar la base de datos, así que ni se
entera de que su sesión está revocada. Seguirá funcionando hasta que caduque, como mucho 15 minutos.

RN-20.5 lo recoge como límite conocido y asumido: es la contrapartida de no consultar la BBDD en cada
petición autenticada. Lo que **sí** falla inmediatamente es el siguiente refresco: la condición 4 de
RN-20.4 comprueba `revoked_at IS NULL` de la familia, no pasa, y el usuario queda fuera.

Cerrar esa ventana exigiría una lista negra de tokens consultada en cada petición, que es justo el
coste que la arquitectura evita. CU-03 lo anota como posible incremento futuro.
</details>

**2. Si eliminas la tabla `sessions` y mueves `revoked_at`, `revoked_reason` y `absolute_expires_at`
a `refresh_tokens`, ¿qué se rompe?**

<details><summary>Respuesta</summary>

Tres cosas, en orden de gravedad:

1. **El tope de 30 días deja de existir de facto.** Al copiarse en cada sucesor, la rotación lo
   empuja hacia adelante y la sesión se vuelve eterna, que es precisamente lo que RN-20.3 quiere
   impedir.
2. **La revocación por reuso pasa de una sentencia a un recorrido.** Habría que localizar y actualizar
   todas las filas de la cadena; y para localizarlas necesitas un identificador de cadena, con lo
   que acabas reinventando `session_id` como columna.
3. **CU-04 se vuelve inexpresable.** «Todas las sesiones del usuario menos la actual» no se puede
   escribir si «la actual» no tiene identidad.

Además, `absolute_expires_at` es un atributo de la familia, no del token: repetirlo en cada fila lo
convierte en un dato duplicado que puede divergir. Sacarlo a su tabla es normalizar.
</details>

**3. Un usuario tiene la aplicación abierta en dos pestañas. Las dos detectan a la vez que el JWT
caducó y las dos llaman a refrescar con el mismo secreto T3. ¿Se revoca su sesión por reuso?**

<details><summary>Respuesta</summary>

**No debería, y por eso RN-20.4 exige que el marcado sea una única sentencia condicionada.**

`UPDATE refresh_tokens SET used_at = now() WHERE token_id = @id AND used_at IS NULL` es atómico: de
las dos peticiones concurrentes, PostgreSQL solo deja que una afecte a una fila. La que devuelve 1
fila emite el sucesor; la que devuelve 0 sabe que llegó tarde.

Con dos viajes separados (leer y luego escribir) las dos verían `used_at` a NULL, las dos emitirían
sucesor, y tendrías dos cadenas divergentes en la misma familia.

Dicho esto, es una condición de carrera real y **la regla no distingue** entre «dos pestañas del
usuario legítimo» y «un atacante»: si la segunda llega a presentar el token después del canje, se
revoca la familia. Es la decisión deliberada de RN-20.4 (*«desde el servidor no hay forma de saber
cuál»*), y la mitigación correcta está en el cliente: EC-40.7 exige que el refresco viva **solo** en
`lib/api-client.ts`, un único punto que serializa los refrescos concurrentes en uno. Ese es el
motivo de EC-40.7, y ahora se entiende por qué es una regla y no una preferencia.
</details>

**4. ¿Por qué `refresh_tokens` guarda `token_hash` y no el secreto?**

<details><summary>Respuesta</summary>

Por RN-SEG-02, y por la misma lógica que las contraseñas: si alguien lee la tabla —una copia de
seguridad mal guardada, una inyección SQL, un volcado en un log— con los secretos en claro se lleva
las sesiones activas de todos los usuarios y puede suplantarlos hasta que caduquen.

Con el hash no puede: para canjear un token hay que presentar el secreto, y del SHA-256 no se vuelve
atrás. La verificación funciona igual porque el servidor hashea lo que recibe y compara hashes.

Un matiz interesante: aquí basta SHA-256, mientras que las contraseñas exigen Argon2 (RN-SEG-01). No
es incoherencia. Argon2 es deliberadamente lento para frenar la fuerza bruta contra secretos que
elige un humano y que suelen tener poca entropía. El secreto de un token de refresco lo genera el
servidor con un generador criptográfico: tiene entropía suficiente para que la fuerza bruta sea
inviable con o sin función lenta, y en cambio se verifica en cada refresco, donde la lentitud sí
costaría.
</details>

---

**Siguiente:** `05-estructura-y-clases.md` — dónde va cada clase y cómo se usa `IAppDbContext` desde
los manejadores.
