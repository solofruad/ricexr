# Una partida de punta a punta {#sec:partida}

Una partida de Rice XR sigue siempre el mismo recorrido: del menú principal a la elección del plano azul, luego los cuatro niveles en orden y, al final, el guardado del resultado. Hay atajos para saltar pasos ya conocidos.

## Recorrido completo {#sec:mapa}

El inicio de la sesión, de arriba abajo, es el de la @fig:u05-mapa. Los óvalos marcan el comienzo y el final de cada recorrido, y los rombos son preguntas: siga la flecha con la respuesta que corresponda a su caso.

```mermaid {#fig:u05-mapa caption="Mapa de navegación: inicio de la sesión" width=14.5}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 6, "wrappingWidth": 520}} }%%
flowchart TD
  M(["El jugador pulsa «Iniciar» en el menú principal"])
  D1{"¿Está activado el ajuste<br/>«Omitir intro»?"}
  I["Se muestran cuatro paneles de bienvenida que explican el juego; en el último, el jugador pulsa «Continuar»"]
  S["Aparece un plano azul sobre cada mueble válido; el jugador elige uno manteniendo la mano sobre él, o apuntándolo con el rayo, unos 3 segundos, y sobre ese mueble se despliega la isla de terreno donde crecerán las hojas"]
  L(["Comienza el primer nivel"])
  M --> D1
  D1 -->|"No"| I
  D1 -->|"Sí: se salta la bienvenida"| S
  I --> S
  S --> L
```

El ciclo que se repite en cada nivel, hasta el fin de sesión, es el de la @fig:u05-ciclo.

```mermaid {#fig:u05-ciclo caption="Mapa de navegación: ciclo de nivel y fin de sesión"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 6, "wrappingWidth": 540}} }%%
flowchart TD
  S0(["Comienza la partida en el nivel 1, o en el nivel 2 si está activado «Omitir tutorial»"])
  PN["Se muestra un panel con los cuatro niveles, que destaca el que va a empezar, y un botón «CONTINUAR»; el jugador lo pulsa"]
  D1{"¿Qué nivel<br/>empieza?"}
  TUT["Unos mensajes guían al jugador<br/>para agarrar, observar y<br/>diagnosticar una hoja"]
  PRES["Tres paneles presentan la<br/>enfermedad y luego queda a la<br/>vista una ficha para consultarla"]
  FIN["El jugador diagnostica sin<br/>mensajes guía, sin ficha de<br/>la enfermedad y sin pistas"]
  DIAG["El jugador agarra hojas e indica la enfermedad y la severidad de cada una, hasta acertar las que pide el nivel; aparece el mensaje «¡Excelente trabajo!»"]
  D2{"¿Quedan<br/>niveles?"}
  FS(["Se muestran los resultados de la partida; el jugador escribe su apodo y pulsa «CONTINUAR» para guardarlos y regresar al menú principal"])
  S0 --> PN
  PN --> D1
  D1 -->|"Nivel 1"| TUT
  D1 -->|"Nivel 2 o 3"| PRES
  D1 -->|"Nivel final"| FIN
  TUT --> DIAG
  PRES --> DIAG
  FIN --> DIAG
  DIAG --> D2
  D2 -->|"Sí: empieza<br/>el siguiente"| PN
  D2 -->|"No"| FS
```

En el nivel final, antes del panel con los cuatro niveles aparece un aviso titulado «Último nivel».

Durante la partida puede abrir las opciones para hacer una pausa o volver al menú principal (@fig:u05-opciones).

```mermaid {#fig:u05-opciones caption="Opciones en partida: abrir, cerrar y salir"}
%%{init: {"flowchart": {"minNodeWidth": 10, "padding": 6, "wrappingWidth": 265}} }%%
flowchart TD
  X(["El jugador hace el gesto de abrir las opciones con la mano izquierda, o pulsa el botón ☰ en el mando izquierdo"])
  D1{"¿El jugador tiene<br/>una hoja agarrada?"}
  N(["El menú de opciones no se abre; el jugador debe soltar la hoja e intentarlo de nuevo"])
  OP["Se abre el menú de opciones; la narración y los paneles quedan en pausa"]
  D2{"¿Qué hace<br/>el jugador?"}
  C(["Se cierra el menú de opciones y la partida continúa"])
  MM(["Se regresa al menú principal y la partida actual no se guarda"])
  X --> D1
  D1 -->|"Sí"| N
  D1 -->|"No"| OP
  OP --> D2
  D2 -->|"Repite el gesto<br/>o pulsa ☰"| C
  D2 -->|"Pulsa «Regresar<br/>al menú»"| MM
```

Las opciones se abren durante la introducción, la elección del plano o un nivel, pero no en el instante en que arranca un nivel (@sec:opciones-partida).

## Atajos y salidas

Los atajos y las salidas están en la @tab:u05-atajos; los ajustes y las opciones se explican en el @sec:opciones.

Tabla: Atajos y salidas de la partida {#tab:u05-atajos}

|Atajo|Dónde está|Qué hace|
|---|---|---|
|«Iniciar (Omitir selección de planos)»|Menú principal, junto a «Iniciar»|Comienza otra partida sobre el mismo mueble de la anterior, sin volver a elegir un plano azul. El botón solo aparece si ya eligió un mueble desde que abrió la aplicación|
|«Omitir intro»|Menú principal, en «Opciones»|Salta los cuatro paneles de bienvenida|
|«Omitir tutorial»|Menú principal, en «Opciones»|La partida empieza en el nivel 2|
|Opciones en partida|Con la mano izquierda: palma hacia la cara y pinza, o esa palma abierta hacia arriba durante 1 s. Con los mandos: botón ☰ del mando izquierdo|Pausa la narración y los paneles, y muestra las opciones frente a usted|
|«Regresar al menú»|Opciones durante la partida|Termina la partida en curso y vuelve al menú principal|
|«Salir de la app»|Menú principal, en «Opciones»|Cierra Rice XR|
