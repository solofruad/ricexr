# Índice propuesto

Cada capítulo se escribe en un archivo propio: `src/<manual>/NN-slug.md`.

## Manual de Usuario

| # | Capítulo | Contenido | Figuras / tablas previstas |
|---|---|---|---|
| 01 | Introducción | Qué es Rice XR, para quién es, cómo leer el manual, convenciones | — |
| 02 | Requisitos y preparación | Meta Quest, escaneo del espacio, seguimiento de manos, seguridad y comodidad | Tabla de requisitos |
| 03 | Instalación y arranque | Instalar el APK, abrir la app, permisos | — |
| 04 | Cómo interactuar | Manos o mandos, tocar (poke), agarrar (pinza), señales al pasar y al pulsar | Figura de agarre, tabla de gestos |
| 05 | Mapa de navegación | Recorrido completo de pantallas y rutas alternativas | **Figura: mapa de navegación**, tabla de pantallas |
| 06 | Menú principal | Iniciar, iniciar sin elegir superficie, leaderboard, opciones | Figura del menú |
| 07 | Introducción de sesión | Los 4 paneles y el botón «¡Estoy listo/a!» | — |
| 08 | Elegir la superficie | Mantener la mano unos 3 s hasta que se llene la barra, la isla de pasto | Figuras del plano y del terreno |
| 09 | Tutorial guiado | Los actos, qué pide cada mensaje, mensaje final | Figura del mensaje, tabla de actos |
| 10 | Niveles de aprendizaje | Panel del nivel, los 3 paneles de la enfermedad, la ficha de consulta | Figura de la ficha |
| 11 | Diagnosticar una hoja | Agarrar, observar, pistas, selector de enfermedad y severidad, escala, aciertos y errores | Figuras del selector y de las escalas |
| 12 | Fin de nivel y de sesión | Las hojas se encogen, guardar, apodo, leaderboard | Figuras del fin de sesión y del leaderboard |
| 13 | Opciones | En el menú y durante la partida (gesto de palma, botón ☰), «Regresar al menú» | Figuras de las opciones y del gesto, tabla de ajustes |
| 14 | Solución de problemas | Síntomas, causas y soluciones | Tabla de problemas |
| 15 | Glosario | Términos | Tabla |
| A | Anexo: las enfermedades | Pyricularia y Rhynchosporium, síntomas y escala visual | Figuras de las escalas |

## Manual Técnico

| # | Capítulo | Contenido | Figuras / tablas previstas |
|---|---|---|---|
| 01 | Introducción | Propósito, alcance, audiencia, convenciones, cómo leer | — |
| 02 | Visión general | Qué hace el sistema, contexto de uso, stack | **Diagrama de contexto**, tabla del stack |
| 03 | Entorno de desarrollo | Unity 6000.4.0f1, paquetes, OpenXR y Meta, abrir el proyecto, probar en el editor (atajos C y O) | Tabla de paquetes |
| 04 | Estructura del proyecto | Árbol de carpetas, reglas, mover assets con su `.meta`, referencias por ruta | Figura del árbol |
| 05 | Arquitectura | Principios, bus de eventos, orquestador, separación de la presentación, trampa de orden | **Diagrama de componentes**, tabla de eventos |
| 06 | Máquina de estados y flujos | `FlowState` y transiciones; secuencias de inicio, nivel, tutorial, diagnóstico y fin | **Diagrama de estados**, 5 diagramas de secuencia |
| 07 | Mapa de navegación técnico | Pantalla → controlador → UXML → eventos | Figura de navegación, tabla de correspondencias |
| 08 | Catálogo de clases | Por subsistema: diagrama de clases + ficha de cada clase (responsabilidad, API, colaboradores) | **4 diagramas de clases**, fichas en tablas |
| 09 | Modelo de datos | Datos de autoría (`DiseaseDefinition`, `DiseaseCatalog`, `DiseaseSpot`, `LevelConfig`, narración) y datos guardados (`SessionResult`, JSON/CSV, PlayerPrefs). Aclaración: no hay BD ni ORM | Diagrama de clases del modelo, tablas de campos |
| 10 | Interacción XR y entorno | MRUK, Interaction SDK, manos y mandos, gestos, planos | Tabla de entradas |
| 11 | UI Toolkit en el espacio | Tamaño en metros, ocultar y animar, botones poke, USS | Figura del montaje de un panel |
| 12 | Narración y audio | Biblioteca de líneas, reglas de repetición, reproductor | Tabla de reglas |
| 13 | Pipeline de contenido: de la foto a la hoja | Procesar la foto, modelar en Blender, separar tallo y base, origen, viento (`Col`), nombres y severidad, exportar el FBX, migrador, verificación | Figuras de tu tutorial, **diagrama del pipeline** |
| 14 | Guías de mantenimiento | Agregar hoja, enfermedad, nivel, línea de narración, evento al bus, panel de UI | Listas de verificación |
| 15 | Pruebas | Tests EditMode, cómo correrlos, qué cubren | Tabla de tests |
| 16 | Build y despliegue | Android/IL2CPP, firma, AndroidManifest, `adb pull` de las sesiones | Tabla de configuración |
| 17 | Depuración y problemas conocidos | Trampas conocidas, limitaciones | Tabla |
| A | Anexo: mapa de archivos fuente | Archivo → clase → responsabilidad | Tabla |
| B | Anexo: glosario | — | Tabla |
