# Qué es Rice XR y qué necesita {#sec:introduccion}

Rice XR lleva el diagnóstico de enfermedades del arroz a un entorno de realidad mixta sobre Meta Quest.

## Qué es Rice XR

Rice XR es una experiencia educativa de **realidad mixta** para cascos Meta Quest. En la realidad mixta usted sigue viendo su entorno real a través del casco (función llamada *passthrough*) y sobre él aparecen objetos virtuales.

Una partida transcurre así:

1. El casco reconoce las superficies de la habitación, como mesas, muebles de almacenamiento o camas, y la aplicación marca cada superficie válida con un rectángulo azul llamado **plano**. Usted elige uno de esos planos para montar allí su laboratorio (@sec:superficie).
2. Sobre el mueble elegido aparece una pequeña isla de terreno con hojas de arroz.
3. Usted agarra una hoja, observa sus manchas y **diagnostica la enfermedad y su severidad** (cuánto de la hoja está dañado) en un menú flotante (@sec:diagnostico).
4. La partida avanza por cuatro niveles: un tutorial guiado, un nivel para cada enfermedad con ayudas de consulta y un nivel final sin ayudas (@sec:niveles).

Las enfermedades que se estudian son dos:

- **Añublo del arroz** (*Pyricularia oryzae*).
- **Escaldado del arroz** (*Rhynchosporium oryzae*).

## Alcance

Este manual cubre los temas marcados con «Sí» en la @tab:u01-alcance; el resto corresponde a otra documentación.

Tabla: Alcance del manual de usuario {#tab:u01-alcance}

| Tema | ¿Se explica aquí? | Dónde |
|---|---|---|
| Preparación del casco, instalación e interacción en realidad mixta | Sí | En el @sec:introduccion y el @sec:interaccion |
| Recorrido completo: menú, superficie, niveles, diagnóstico y fin de sesión | Sí | En el @sec:partida |
| Opciones en el menú y durante la partida | Sí | En el @sec:opciones |
| Problemas frecuentes, glosario y fichas de las enfermedades | Sí | En el @sec:ayuda y el @sec:anexo |
| Código fuente, arquitectura en Unity y modelado de hojas | No | Manual Técnico |

## A quién está dirigido

Este manual está escrito para agricultores, jugadores, formadores y personas que prueban la aplicación. No requiere conocimientos de programación ni de fitopatología, ni experiencia previa con cascos de realidad virtual.

## Cómo leer este manual

- Si es su primera vez, lea los capítulos en orden (@tab:u01-capitulos).
- Si busca resolver un problema, vaya directamente a la @sec:problemas.
- Los términos técnicos se explican la primera vez que aparecen y se reúnen en la @sec:glosario.
- Las referencias en azul a secciones, figuras y tablas (por ejemplo, «@sec:interaccion») son enlaces: al pulsarlas en el documento lo llevan a su destino. Cuando una figura o tabla está lejos, la referencia indica también su página.

Tabla: Organización del manual {#tab:u01-capitulos}

|Capítulo|Contenido|
|---|---|
|1|Qué es Rice XR y, antes de jugar, requisitos, preparación, instalación y arranque|
|2|Cómo interactuar|
|3|Una partida de punta a punta: recorrido general, menú principal, introducción, elección de la superficie, los niveles, cómo diagnosticar una hoja, cada nivel en detalle y el fin de la sesión|
|4|Opciones, en el menú y durante la partida|
|5|Solución de problemas y glosario|
|Anexo A|Las dos enfermedades y su escala visual|

## Convenciones

Los mensajes destacados se presentan así:

> **Nota:** información complementaria.

> **Importante:** algo que conviene no pasar por alto.

> **Consejo:** una sugerencia para facilitar el uso.

Los textos que aparecen en la aplicación se escriben entre comillas angulares, por ejemplo «Iniciar».
