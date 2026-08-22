---
name: informacion-desarrollo
description: Anota en `docs/información_desarrollo.md`, el diario de aprendizaje personal del autor, los conceptos y el conocimiento operativo que va descubriendo mientras desarrolla: cómo funciona un mecanismo, qué hace realmente un comando, qué significa un concepto que ha tenido que investigar y qué se decidió al implementar algo. Úsala siempre que acabes de explicarle cómo funciona algo (comandos de `dotnet ef`, migraciones, EF Core, PostgreSQL, user-secrets, Vite, React, configuración, scraping), de aclararle un concepto que le costaba entender, o de diagnosticar un error cuyo origen merece recordarse; y cuando diga «documenta esto», «apunta esto», «write this down», «add this to informacion_desarrollo». Que el contenido ya esté en otro documento del repositorio no la desactiva: aquí duplicar es legítimo. Ofrécela de forma proactiva tras cualquier aclaración que haya costado averiguar, aunque no la pida.
---

# Registrar información de desarrollo

`docs/información_desarrollo.md` es el **diario de aprendizaje personal** del autor del
proyecto: conceptos que ha entendido, herramientas que ha averiguado cómo usar, mecanismos
que ha tenido que destripar para avanzar. Se escribe para un único lector —él mismo, dentro
de seis meses, sin memoria de la conversación que originó la entrada.

Dos consecuencias que lo distinguen del resto de documentos del repositorio:

- **Duplicar está bien.** No compite con `stack_tech.md`, `arquitectura-de-datos.md` ni
  ningún otro. Si algo ya está dicho en otro sitio y aun así merece quedar registrado aquí
  con sus propias palabras, se registra. No hay que enrutar contenido fuera de este fichero.
- **Es material en bruto, no material de presentación.** Nadie más lo va a leer. Parte de su
  función es servir de cantera: cuando un concepto acumulado aquí madure, puede formalizarse
  después en el documento de diseño que corresponda. Ese trasvase es un acto aparte y
  deliberado, no algo que haya que anticipar al escribir la entrada.

Los conceptos generales entran igual que los detalles específicos del proyecto. Que algo sea
conocimiento estándar de EF Core, de PostgreSQL o de React no lo descalifica: si hubo que
averiguarlo, es exactamente lo que este diario existe para retener.

## El criterio central: describe la cosa, no aconsejes sobre ella

Una entrada responde a **qué es**, **para qué sirve** y **cómo se comporta en las operaciones
que este proyecto ejecuta**. No responde a *qué deberías hacer al respecto*.

Esto importa porque el documento se lee meses después, descontextualizado. Un hecho sobre el
mecanismo sigue siendo cierto y útil entonces. Un consejo («no conviene tocarlo a mano»,
«es buena práctica…») dependía del contexto en el que se dio, y sobre todo empuja los hechos
hacia abajo: quien consulta el documento tiene que atravesar párrafos de recomendaciones para
llegar a lo que buscaba.

### Ejemplo calibrado

Así se documenta `__EFMigrationsHistory`:

```markdown
### `__EFMigrationsHistory`

Tabla que EF Core crea y mantiene para registrar qué migraciones se han aplicado. Es lo que
hace idempotente a `dotnet ef database update`: compara esa tabla con los ficheros de
`Migrations/` y aplica solo lo pendiente.

- `database update` inserta una fila por cada migración aplicada.
- `database update 0` revierte todas las migraciones y deja la tabla **vacía**, no la elimina.
- `database drop` la elimina junto con el resto de la base de datos.
```

Entra la **función** de la tabla y su **comportamiento bajo los comandos que se usan aquí**
— incluido el detalle de que `update 0` la vacía sin borrarla, que es justo lo que no se
adivina leyendo la documentación oficial por encima.

No entra:

- «No es recomendable modificarla manualmente» → consejo.
- «Es análoga a los commits de git…» → analogía pedagógica, sirve en una conversación, no en
  una referencia.
- Una explicación de qué es una migración → merece su propia entrada, no diluir esta. Cada
  entrada trata una cosa.

### La excepción que parece consejo pero es hecho

Las decisiones ya tomadas son hechos y sí entran: «las migraciones se generan code-first, no
se escriben scripts SQL a mano», «el rol de conexión es `tfg_app`, no `postgres`». Describen
cómo son las cosas, no qué convendría hacer.

La prueba, frase a frase: **¿esto explica cómo funciona algo, o me dice cómo comportarme?**
Lo primero se queda. Lo segundo sobra — y sobra precisamente porque el lector es quien tomó
esas decisiones: el consejo ya lo tiene interiorizado, lo que se le habrá olvidado es el
mecanismo.

## Cada cosa, resumida

Apunta a 3–8 líneas de prosa por entrada, más el bloque de comandos si lo hay. Una entrada que
pasa de ~25 líneas casi siempre es una de estas dos cosas: dos entradas mezcladas, o una
entrada que se ha ido a justificar en lugar de describir. Revísala antes de darla por buena.

Cuando hay tres o más elementos paralelos (variantes de un comando, orígenes de configuración,
errores frecuentes), una tabla lee mejor que una lista de párrafos.

## Forma de una entrada

```markdown
### <La cosa concreta, nombrada como se la nombra en el código o en la terminal>

<1–3 frases: qué es y para qué sirve.>

<Comando o fragmento ejecutable tal cual, si aplica.>

<Comportamiento relevante que no sea obvio, en lista si son varios casos.>
```

Titula con el nombre real: `` `__EFMigrationsHistory` ``, `` `dotnet ef migrations add` ``,
`user-secrets`. Quien busca en el fichero busca ese literal, no una perífrasis.

Cuando algo tiene un orden de ejecución obligatorio (preparar el clúster antes de migrar,
configurar antes de arrancar), numera las subsecciones. El orden es información.

## Dónde colocarla

Añade la entrada bajo la sección `##` temática que le corresponda, o crea una nueva si no
existe ninguna que encaje. Respeta la estructura que ya tiene el fichero en lugar de apilar
todo al final.

Agrupa por tema, no por fecha. Un diario ordenado cronológicamente obliga a recordar *cuándo*
aprendiste algo para encontrarlo; ordenado por materia, basta con recordar *de qué* era.

Cuando la entrada toque algo que ya está tratado formalmente en otro documento
(`stack_tech.md`, `arquitectura-de-datos.md`, `file_structure.md`, `especificacion-funcional.md`,
`logica-de-negocio.md`), escríbela igualmente y añade una línea al final apuntando allí:

```markdown
Tratado formalmente en `file_structure.md` §3.
```

No es para evitar la duplicación —la duplicación aquí es legítima— sino para que el día que
este material se formalice sepas con qué documento tienes que reconciliarlo.

## Higiene

**Verifica antes de escribir.** Ejecuta el comando, consulta la tabla, comprueba el privilegio.
Ya pasó en este repositorio: se documentó que el rol `tfg_app` se había creado sin `CREATEDB`
y una comprobación posterior (`SELECT rolcreatedb FROM pg_roles WHERE rolname = 'tfg_app'`)
demostró lo contrario. Una referencia con hechos falsos es peor que no tener referencia.

**No pegues salida de terminal en bruto.** La primera versión de este documento era un volcado
de consola con comandos cortados a mitad (`dotnet ef migrations script -p Backend/src/Tsrc/…`)
que nadie podía ejecutar. Reescribe en prosa y bloques de código que funcionen copiados tal cual.

**Comandos completos y reales.** Con las rutas de este repositorio, no genéricas:
`-p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api`, no `-p <infra> -s <api>`.

**Nunca credenciales.** Contraseñas, cadenas de conexión reales y secretos de firma van como
marcador: `Password=<contraseña>`. El documento está versionado.

**Español**, conforme a la convención del proyecto. Los identificadores, nombres de fichero y
comandos se citan literalmente en su idioma original.

## Segundo ejemplo: una herramienta

````markdown
### `dotnet ef` y los dos proyectos

Las migraciones viven en `Tfg.Infrastructure` pero la cadena de conexión está en la
configuración de `Tfg.Api`, así que todo comando de EF necesita los dos parámetros:

- `-p` (*project*): dónde están las migraciones y el `DbContext`.
- `-s` (*startup*): de dónde se lee la configuración. Sin `IDesignTimeDbContextFactory`,
  `dotnet ef` arranca el host de este proyecto y hereda sus *user-secrets*.

```bash
dotnet ef migrations add <Nombre> -p Backend/src/Tfg.Infrastructure -s Backend/src/Tfg.Api
```

Con `--connection "<cadena>"` se ignora esa configuración para un único comando, que es la vía
para aplicar migraciones con un rol distinto al de ejecución de la API.
````

Fíjate en lo que hace: explica el mecanismo (por qué hacen falta dos rutas), da el comando
ejecutable y menciona la variante útil. No argumenta si separar privilegios es buena idea.

## Antes de dar por hecha la entrada

- ¿Se entiende sin la conversación que la originó?
- ¿Cada frase aporta un hecho, o alguna solo recomienda?
- ¿Los comandos funcionan copiados tal cual, con las rutas reales?
- ¿Está bajo la sección temática que le corresponde?
- ¿Trata una sola cosa?
