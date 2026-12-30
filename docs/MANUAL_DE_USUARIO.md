# Manual de usuario — Rice XR

> **Para quién es:** jugadores y formadores que van a usar la experiencia en unas Meta Quest.
> **Qué es Rice XR:** una experiencia educativa de **realidad mixta**. Sobre una superficie real de tu entorno (mesa, suelo) aparecen hojas de arroz; tu trabajo es agarrarlas, observar sus lesiones y diagnosticar **enfermedad + severidad**. Al final de cada partida puedes guardar tu resultado con un apodo y ver la clasificación.
> **Cómo leer esto:** sigue el [recorrido de una partida](#recorrido-de-una-partida) si es tu primera vez; usa las secciones siguientes como referencia.

En este documento, **"comportamiento verificado"** significa que está implementado y confirmado en el proyecto actual; **"requisito previo"** es una condición necesaria de configuración de Meta para que funcione; y **"recomendación general"** es una pauta de comodidad/seguridad estándar en MR, no un texto que muestre la propia aplicación.

> Algunas figuras de este manual son marcadores de posición a la espera de captura y muestran el texto `PENDIENTE DE CAPTURA`. Se reemplazan sobrescribiendo el archivo con el mismo nombre en `docs/images/`; no hace falta editar este documento.

---

## Recorrido de una partida

1. [Prepara el casco y el entorno](#preparación-entorno-y-seguridad).
2. [Abre la aplicación](#lanzar-la-aplicación-y-menú-principal).
3. Pulsa **Iniciar** (o la ruta que omite la selección de plano, si ya jugaste antes).
4. Ve la introducción y pulsa el botón del último panel cuando estés listo/a.
5. Toca una superficie azul para elegir dónde montar el laboratorio.
6. Completa el **tutorial guiado** (agarrar → observar → pista → diagnosticar).
7. Diagnostica las hojas de los niveles de **Añublo** y **Escaldado** con la ficha de consulta a la vista.
8. Supera el **nivel final sin ayudas**.
9. Escribe tu apodo y pulsa **Guardar** para registrar el resultado.

---

## Preparación, entorno y seguridad

### Requisitos previos (configuración Meta)

- La aplicación usa **passthrough** y **escaneo de la habitación (Scene)**. En el casco, la **Detección de la habitación / Spatial Setup** de Meta debe estar configurada para que la app detecte superficies reales. Sin una habitación escaneada, no aparecerán planos azules donde elegir superficie.
- El seguimiento de manos y el de mandos son **excluyentes** (configuración del proyecto). Usa uno u otro; si cambias de modalidad, asegúrate de que el casco lo detecte correctamente.

### Recomendaciones generales de comodidad y seguridad

> Estas son pautas estándar de realidad mixta, **no** mensajes que muestre la app.

- Juega de pie o sentado con **espacio libre alrededor** y dentro del **límite de juego (Guardian)** del casco.
- Mantén la zona de la mesa/suelo **despejada**: vas a extender las manos para agarrar hojas sobre la superficie.
- Si sientes mareo o fatiga, **detente y descansa**; la actividad no tiene límite de tiempo.
- Asegúrate de que el área esté **bien iluminada** y sin espejos ni superficies muy reflectantes, para un seguimiento de manos fiable.
- Ten en cuenta el mobiliario real aunque esté en passthrough: la app **no** pinta colisiones sobre los objetos del entorno, solo la "isla" de terreno y las hojas.

---

## Instalar la aplicación

> **Requisito previo.** Rice XR no está publicada en ninguna tienda: es una build de desarrollo. Estas instrucciones son para instalar una compilación en un casco de pruebas.

1. Activa el **modo desarrollador** en el casco y la **depuración USB**.
2. Compila un APK de Android desde Unity (**Android**, **IL2CPP**, **ARM64**) o pide el APK ya compilado a quien mantiene el proyecto.
3. Instálalo con **Meta Quest Developer Hub** o por consola:

   ```text
   adb install -r riceXR.apk
   ```

4. Si ya había una versión instalada, la instalación la reemplaza y **conserva** los ajustes (`PlayerPrefs`) y el historial (`sessions.json`) del casco.

> **Limitación verificada:** el proyecto no tiene identidad de firma configurada ni un identificador de release propio. No existe un APK firmado para distribución; el APK que se instala es una build de desarrollo.

---

## Lanzar la aplicación y menú principal

Al abrir la app verás el **menú principal** con:

- El título **RICE XR**.
- La **clasificación (leaderboard)** siempre visible con los resultados guardados en este casco.
- El botón **Opciones**.
- El botón **Iniciar**.
- El botón **Iniciar** con la nota **«(Omitir selección de planos)»**, visible **solo si** ya hay una superficie guardada de una partida anterior.

![Menú principal con la clasificación y los dos botones de inicio](images/01-menu-principal.png)

*Menú principal. El botón «(Omitir selección de planos)» solo aparece cuando existe una superficie guardada.*

> Comportamiento verificado: el menú muestra «(Omitir selección de planos)» únicamente cuando existe un plano seleccionado de una sesión previa.

---

## Las dos rutas de inicio

### Ruta normal — **Iniciar**

1. Pulsa **Iniciar**.
2. Verás la **introducción de sesión** (si no la desactivaste en Opciones).
3. Después se detectan las superficies y eliges un plano azul.

### Ruta con plano reutilizado — **Iniciar (Omitir selección de planos)**

1. Pulsa el botón **Iniciar** que lleva la nota «(Omitir selección de planos)».
2. La app **reutiliza la superficie elegida en la sesión anterior** (no vuelve a mostrarte los planos azules) y despliega de nuevo el terreno sobre ella.

> Comportamiento verificado: esta ruta solo está disponible si el casco conserva el plano de una sesión anterior. Si cambias de habitación, usa la ruta normal para elegir una superficie nueva.

---

## Introducción de sesión

Si no está desactivada en Opciones, antes de elegir superficie se muestran **cuatro paneles** que explican qué vas a hacer. Cada panel aparece solo durante unos segundos y en el **último** debes tocar el botón de continuar para seguir.

> Comportamiento verificado: las duraciones actuales de los paneles son 8, 8, 12 y 12 segundos; el último espera a que toques el botón. La voz de cada panel se reproduce si las voces están activadas.

---

## Seleccionar la superficie

1. Sobre las superficies reales detectadas aparecen **planos azules** (uno por superficie válida).
2. **Toca con el dedo** el plano azul que quieras usar como mesa de trabajo.
3. Al tocar, los planos se encogen y sobre la superficie elegida se despliega una **isla de terreno** donde crecerán las hojas.

![Plano azul interactivo sobre una superficie real](images/02-plano-azul.png)

*El plano azul marca una superficie detectada. Se elige tocándolo con el dedo.*

![Isla de terreno con las hojas ya crecidas](images/03-terreno-isla.png)

*Tras elegir el plano, la isla de terreno se despliega y las hojas crecen sobre ella.*

> Requisito previo: para que aparezcan planos, la **Scene/Spatial Setup** de Meta debe estar hecha y la app debe tener permiso de escena.
> Comportamiento verificado: el tamaño del plano se toma de la superficie real detectada.

---

## El tutorial guiado

El primer nivel es un **tutorial** que te guía paso a paso. La guía es **un mensaje a la vez** frente a ti (más la voz, si está activada):

| Paso | Qué te pide |
|---|---|
| **Toma una hoja** | Agarra una hoja de la mesa con la mano. |
| **Obsérvala** | Gírala y busca las manchas. |
| **Los síntomas aparecen** | Las manchas quedan marcadas en la hoja (pista). |
| **Diagnostica** | Elige enfermedad y severidad en el menú y confirma. |
| **¡Bien hecho!** | Diagnostica otra hoja por tu cuenta. |

![Mensaje del tutorial frente al jugador](images/05-mensaje-tutorial.png)

*Durante el tutorial la guía aparece como un único mensaje anclado frente a la cabeza.*

> Comportamiento verificado: durante el tutorial, el **menú de diagnóstico está bloqueado** salvo en el acto de diagnosticar, y las **pistas (marcadores) se revelan solo en el acto correspondiente**. Si sueltas la hoja antes de diagnosticar, la guía vuelve al acto de agarrar y, al volver a agarrarla, retoma el acto donde estabas.

---

## Cómo interactuar (solo lo soportado)

| Acción | Cómo se hace |
|---|---|
| Agarrar/soltar una hoja | **Manos:** pellizca la hoja (pulgar-índice). **Mando:** usa el accionador de agarre. |
| Tocar un plano azul o un botón | Tócalo con el dedo (o con el puntero del mando). |
| Abrir opciones en partida | **Manos:** palma izquierda hacia arriba y mano abierta, **mantén ~1 segundo**. **Mando:** botón ☰ del mando **izquierdo**. |
| Escribir el apodo | Usa el teclado virtual de Quest que aparece al llegar al panel de fin. |

![Gesto de palma izquierda para abrir opciones](images/12-gesto-opciones.png)

*El gesto de opciones es de flanco: hay que soltarlo para que vuelva a contar.*

> Comportamiento verificado: manos y mandos son **excluyentes** (no se usan a la vez). El botón ☰ del mando **derecho** está reservado por el sistema Meta (no abre opciones).
> Comportamiento verificado: el gesto de opciones es **de flanco** — hay que soltarlo para que vuelva a contar, y **no** se abre si tienes una hoja agarrada.
> Requisito previo: la frecuencia de seguimiento de manos debe coincidir entre la configuración del proyecto y el manifiesto generado; si el gesto no responde, revisa la nota en [Limitaciones verificadas](#limitaciones-verificadas).

---

## Agarrar y observar hojas

- Cada hoja se agarra individualmente. Al tenerla en la mano, aparece un **menú de diagnóstico** flotante frente a ti, a un lado.
- Puedes **girar la hoja** para ver las lesiones de cerca.
- Las hojas **sanas** también se pueden agarrar, pero **no suman progreso**.

![Agarre de una hoja con pinza pulgar-índice](images/04-agarre-pinza.png)

*La hoja se agarra con una pinza pulgar-índice. La base queda sobre la mesa.*

> Comportamiento verificado: las hojas sanas no muestran manchas ni marcadores y no cuentan para completar el nivel.

---

## Marcadores y pistas (visibles / a revelar)

- Algunas hojas pueden mostrar **marcadores**: etiquetas junto a la lesión con el nombre de la enfermedad y su severidad.
- **Comportamiento verificado:** en la versión actual, los marcadores se **revelan solo durante el tutorial** (en el acto «Los síntomas aparecen»), como pista guiada. En los niveles de aprendizaje la ayuda de referencia es la **ficha de consulta** (ver abajo), y en el nivel final no hay ayuda visual.

---

## Diagnosticar (enfermedad + severidad)

Con la hoja en la mano, el menú te pide dos cosas:

1. **Elige la enfermedad.** Las opciones son:
   - **Añublo del arroz** (*Pyricularia oryzae*)
   - **Escaldado del arroz** (*Rhynchosporium oryzae*)

![Selector de enfermedad](images/06-diagnostico-enfermedad.png)

*Primer paso del diagnóstico: elegir la enfermedad.*

2. **Elige la severidad** (cuánto daño ves).
3. Pulsa **Confirmar**.

![Selector de severidad con la opción elegida](images/07-diagnostico-severidad.png)

*Segundo paso: elegir la severidad y confirmar.*

> Comportamiento verificado: la severidad debe coincidir **exactamente** con la de la hoja (sin margen). La severidad **0** no es una opción: corresponde a una **hoja sana**. Las severidades disponibles son **1–9** para el Añublo y **1, 3, 5, 7, 9** para el Escaldado (el menú solo muestra las válidas de cada enfermedad).

### La escala de severidad

La severidad no se mide con instrumentos: es una **estimación visual** de cuánta superficie de la hoja está afectada. A más manchas y más área cubierta, mayor severidad.

![Escala de severidad de Pyricularia: comparación entre 1 y 5](images/08a-escala-pyricularia.png)

*Añublo del arroz: la escala completa va de 1 a 9. A la izquierda, severidad 1; a la derecha, severidad 5.*

![Escala de severidad de Rynchosporium: comparación entre 1 y 5](images/08b-escala-rinchosporium.png)

*Escaldado del arroz: a la izquierda, severidad 1; a la derecha, severidad 5. Solo se diagnostican los valores 1, 3, 5, 7 y 9.*

La severidad **0** corresponde a una hoja sana y nunca aparece como opción. Durante los niveles de aprendizaje, la **ficha de consulta** que queda junto a las hojas incluye referencias visuales para las severidades **1, 3, 5, 7 y 9**, y el texto "Severidades disponibles" con la lista completa de la enfermedad.

### La ficha de consulta

En los niveles de aprendizaje, junto a las hojas queda flotando una **ficha de consulta** con el nombre de la enfermedad, su descripción, las fotos de referencia y las severidades disponibles. No es un panel que haya que abrir: permanece a la vista mientras juegas, y se actualiza al empezar cada nivel.

![Ficha de consulta junto a las hojas](images/09-ficha-consulta.png)

*La ficha de consulta queda a mano durante los niveles de aprendizaje.*

En el **nivel final** no hay ficha ni pistas.

---

## Aciertos, errores y feedback

- **Acierto:** suena el sonido de acierto y la hoja **se quema y desaparece**. Suma una hoja correcta.
- **Error:** suena el sonido de error y ves un aviso; puedes reintentar.
- El **contador de progreso** indica cuántas hojas correctas llevas de las requeridas.
- Al diagnosticar todas las hojas requeridas del nivel, aparece el mensaje de felicitación y se avanza.

![Feedback de acierto con la hoja quemándose](images/10-feedback-acierto.png)

*El acierto se confirma con el mensaje, el sonido y el quemado de la hoja.*

> Comportamiento verificado: los intentos y fallos quedan registrados en las **métricas** de la sesión (visibles al final), pero los errores no te bloquean: puedes seguir intentándolo.

---

## Completar nivel y sesión

- Hay **cuatro niveles**: tutorial → Añublo → Escaldado → **nivel final mixto sin ayudas**.
- En los niveles de aprendizaje, junto a las hojas queda flotando la **ficha de consulta** (ver [La ficha de consulta](#la-ficha-de-consulta)).
- En el **nivel final** no hay ficha ni pistas: diagnostica por tu cuenta (mezcla hojas de ambas enfermedades y hojas sanas).
- Al completar los cuatro niveles, aparece el **panel de fin de sesión** con tus métricas (tiempo total, fallos y promedio por nivel).

> Comportamiento verificado: cada nivel exige un número fijo de hojas correctas (2 en el tutorial, 3 en cada nivel de aprendizaje y 3 en el final). Las hojas sanas del nivel final son distractores y no suman progreso.

---

## Leaderboard, guardado y apodo

1. En el panel de fin, escribe un **apodo** en el campo (el teclado de Quest se abre solo).

![Panel de fin de sesión con métricas y campo de apodo](images/13-panel-fin-sesion.png)

*El panel de fin muestra las métricas de la partida y pide un apodo antes de guardar.*

2. Pulsa **Guardar**.
3. Si el guardado funciona, verás **«¡Guardado!»** y volverás al menú; si falla, verás **«Error al guardar»** y puedes reintentar.
4. El resultado se añade a la **clasificación** del menú, ordenada por **menor tiempo total = mejor**.

![Clasificación del menú principal](images/14-leaderboard.png)

*La clasificación ordena por tiempo total ascendente: menos tiempo, mejor puesto.*

> Comportamiento verificado: si dejas el apodo vacío, se guarda como «Anonimo». Los datos se guardan **solo en este casco** (`sessions.json`), no se suben a ningún servidor. La clasificación se ordena por tiempo total ascendente.

---

## Opciones y ajustes persistentes

Abre **Opciones** desde el menú principal o, en partida, con el gesto/☰ (ver [Cómo interactuar](#cómo-interactuar-solo-lo-soportado)).

| Ajuste | Qué hace | Por defecto |
|---|---|---|
| **Omitir intro** | Salta los 4 paneles iniciales. | desactivado |
| **Omitir tutorial** | Empieza la sesión en el primer nivel de aprendizaje. | desactivado |
| **Desactivar voces** | Silencia la narración. Activado = sin voces. | desactivado (voces activadas) |
| **Velocidad de voz** | Ajusta la velocidad de la voz (0.5–3). | 1.0 |

![Panel de opciones en partida](images/11-opciones.png)

*En partida, el panel de opciones se ancla a la mano y añade el botón «Regresar al menú».*

> Comportamiento verificado: los ajustes se guardan en el casco (**PlayerPrefs**) y se conservan entre sesiones. La partida **no se pausa** al abrir opciones: solo se suspende el menú de diagnóstico y la narración mientras el panel está abierto.

---

## Volver al menú durante la partida

1. Abre **Opciones** en partida (gesto de palma sostenido o ☰ izquierdo).
2. Pulsa **«Regresar al menú»**.
3. El nivel actual se destruye y vuelves al menú principal.

> Comportamiento verificado: al volver al menú se **conserva el plano seleccionado**, por eso la próxima vez aparece la ruta «(Omitir selección de planos)». Esta es la **única** forma de salir de una partida a medias (no hay pausa ni cierre de la app desde dentro).

---

## Salir de la aplicación

- Dentro de la app **no hay acción de salida**: la única forma de abandonar una partida es **Opciones → Regresar al menú**.
- Para cerrar la aplicación, usa el **menú del sistema Meta** y ciérrala desde ahí.
- Quitarse el casco **no** cierra la app; queda suspendida hasta que vuelvas a ponértelo.

> Recomendación general: es comportamiento estándar de la plataforma, no de la aplicación.

---

## Solución de problemas

| Problema | Qué revisar |
|---|---|
| No aparecen planos azules | Haz la **Scene/Spatial Setup** de Meta; revisa que la app tenga permiso de escena y que la habitación esté bien escaneada. |
| El gesto de opciones no responde | Usa el ☰ izquierdo como alternativa; confirma que no tienes una hoja agarrada y que sostienes la palma ~1 s. Si persiste, mira [Limitaciones verificadas](#limitaciones-verificadas). |
| No se abre el menú de diagnóstico | Tienes que **agarrar** una hoja; durante el tutorial está bloqueado salvo en el acto de diagnosticar. |
| No puedo escribir el apodo | El teclado de Quest debería abrirse solo; toca el campo si no aparece. |
| El resultado no aparece en la clasificación | Vuelve al menú (la clasificación se refresca al volver); confirma que pulsaste **Guardar**. |
| Voces que no suenan | Revisa **Opciones → Voces** y el volumen del casco. |
| La app no arranca tras instalar | Confirma que el casco está en modo desarrollador, que el APK es ARM64 y que la instalación terminó sin errores. |

---

## Limitaciones verificadas

Estas son condiciones **reales del proyecto actual**, no defectos de tu casco:

- La app está pensada para **desarrollo/uso interno**: la identidad Android y la firma usan valores de plantilla, por lo que **no** debe asumirse como lista para distribución en tienda.
- La **frecuencia de seguimiento de manos** difiere entre la configuración del proyecto (`HIGH`) y el manifiesto Android commiteado (`LOW`). Antes de probar gestos, el manifiesto debe regenerarse para que coincidan.
- Solo la escena `Main.unity` está habilitada en la build.
- La **pista/marcadores** sobre la hoja solo se revelan durante el tutorial en la versión actual.
- El sonido de narración depende de clips en `Resources/Audio/Narration/Spanish/`. Hay clips para casi todos los IDs; quedan sin voz `LEVEL2_INTRO/EXPLAIN` y `LEVEL3_INTRO/EXPLAIN` (sustituidas por los paneles de introducción) y `PROGRESS_DONE` (sin clip), aunque el juego aún intenta reproducirlas.

---

## Enlaces

- [MANUAL_TECNICO.md](MANUAL_TECNICO.md) — documentación para desarrolladores.
- [README.md](README.md) — índice de toda la documentación.
- [AGENTS.md](../AGENTS.md) — contexto técnico del proyecto.
- [OPTIONS.md](OPTIONS.md) — detalle del sistema de opciones.
- [ENFERMEDADES.md](../ENFERMEDADES.md) — cómo se configuran las enfermedades.
