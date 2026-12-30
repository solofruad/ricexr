## Diagnosticar una hoja {#sec:diagnostico}

Diagnosticar es la acción central de todos los niveles: agarrar una hoja, reconocer sus manchas, elegir la enfermedad y la severidad en el menú flotante y confirmar.

### Agarrar y observar

1. Acerque la mano o el mando y agarre una hoja con la pinza (o manteniendo el botón lateral de agarre del mando); las hojas no responden al rayo.
2. Gírela para observar las manchas de cerca.
3. Al tenerla en la mano, aparece junto a usted el menú de diagnóstico, del lado opuesto a la mano que sostiene la hoja.

> **Nota:** en el tutorial, el menú aparece cuando la guía llega al paso «Diagnostica» (@sec:tutorial).

### La escala de severidad

La severidad es una estimación visual de cuánta superficie de la hoja está afectada: a más manchas y más área cubierta, mayor severidad. Los valores que puede elegir en cada enfermedad están en la @tab:u10-severidades. Todas las hojas del juego están enfermas, por eso la escala empieza en 1.

Tabla: Severidades que se pueden elegir {#tab:u10-severidades}

|Enfermedad|Valores disponibles|
|---|---|
|Añublo del arroz|1, 2, 3, 4, 5, 6, 7, 8 y 9|
|Escaldado del arroz|1, 3, 5, 7 y 9|

La @fig:u10-escala-pyri y la @fig:u10-escala-rhyn muestran las hojas de referencia que usa el juego para los grados 1, 3, 5, 7 y 9 de cada enfermedad.

![Escala de referencia del añublo del arroz: severidades 1, 3, 5, 7 y 9](../../../../images/08a-escala-pyricularia-5.png){#fig:u10-escala-pyri width=14}

![Escala de referencia del escaldado del arroz: severidades 1, 3, 5, 7 y 9](../../../../images/08b-escala-rinchosporium-5.png){#fig:u10-escala-rhyn width=15}

El añublo admite además los grados 2, 4, 6 y 8, que no tienen imagen en esta escala. Úselos cuando el daño de la hoja quede entre dos imágenes: por ejemplo, el 4 si es mayor que el del 3 y menor que el del 5.

### Paso 1: elegir la enfermedad

El menú muestra el título «Elige la enfermedad» y las dos opciones con su nombre científico (@fig:u10-enfermedad y @tab:u10-enfermedad-partes): Añublo del arroz (*Pyricularia oryzae*) y Escaldado del arroz (*Rhynchosporium oryzae*).

![Selector de enfermedad](../../../../images/06-diagnostico-enfermedad.png){#fig:u10-enfermedad width=11}

Tabla: Elementos del selector de enfermedad señalados en la @fig:u10-enfermedad {#tab:u10-enfermedad-partes}

| N.º | Elemento | Para qué sirve |
|:---:|---|---|
| 1 | Encabezado e indicación | Recuerda observar la hoja que tiene en la mano antes de elegir. |
| 2 | Botones de enfermedad | Permiten seleccionar Añublo del arroz o Escaldado del arroz. |
| 3 | Aviso del paso siguiente | Confirma que después deberá indicar la severidad. |

Pulse la opción que corresponda.

### Paso 2: elegir la severidad y confirmar

Tras elegir la enfermedad, el título cambia a «Elige la severidad» y aparecen los valores disponibles para esa enfermedad (@fig:u10-severidad y @tab:u10-severidad-partes).

![Selector de severidad](../../../../images/07-diagnostico-severidad.png){#fig:u10-severidad width=11}

Tabla: Elementos del selector de severidad señalados en la @fig:u10-severidad {#tab:u10-severidad-partes}

| N.º | Elemento | Para qué sirve |
|:---:|---|---|
| 1 | Enfermedad elegida | Confirma la enfermedad seleccionada en el paso anterior. |
| 2 | Cuadrícula de severidad | Permite marcar el grado estimado. |
| 3 | Botón **Cambiar enfermedad** | Regresa al paso 1 sin enviar el diagnóstico. |
| 4 | Botón **Confirmar** | Envía el diagnóstico. |

1. Pulse el número de severidad que usted estime.
2. Pulse **«Confirmar»**.

> **Importante:** la severidad debe coincidir exactamente con la de la hoja; un valor cercano cuenta como error. El botón «Confirmar» solo se puede pulsar después de elegir un valor.

### Aciertos y errores

- **Acierto** (@fig:u10-acierto): aparece el mensaje **«¡Correcto!»** (1) junto con su avance en el nivel (2), por ejemplo «Llevas 1 de 2 plantas. Te falta 1.» y «¡2 de 2 plantas! Nivel completado.». La aplicación llama «plantas» a las hojas. Suena un sonido y la hoja se quema y desaparece, así que no puede volver a diagnosticarla.
- **Error** (@fig:u10-error): aparece el mensaje **«Incorrecto»** con el texto «La enfermedad o severidad seleccionada son incorrectas.» y suena un sonido. La hoja sigue en su mano y, tras unos segundos, el menú vuelve solo al paso 1 para que lo intente de nuevo.

![Aviso de acierto con el progreso del nivel](../../../../images/10-feedback-acierto.png){#fig:u10-acierto width=8}

![Aviso de error cuando el diagnóstico no coincide](../../../../images/23-feedback-incorrecto.png){#fig:u10-error width=8}

> **Nota:** equivocarse no lo penaliza: no pierde los aciertos que lleva, no se le resta tiempo y puede intentarlo cuantas veces quiera. Cada error solo se anota como un fallo en el resumen del fin de sesión (@sec:fin).
