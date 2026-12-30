# Introducción {#sec:introduccion}

Este manual define la arquitectura, las convenciones y los procedimientos de mantenimiento de Rice XR para el equipo técnico.

## Propósito

El Manual Técnico de Rice XR describe cómo está construido el proyecto y cómo se mantiene. Rice XR es una experiencia educativa de realidad mixta para Meta Quest sobre el diagnóstico de enfermedades del arroz: el jugador elige una superficie real, sobre ella aparecen hojas de arroz y debe diagnosticar cada una indicando enfermedad y severidad. El documento reúne la arquitectura, los flujos, el modelo de datos, el pipeline de contenido y los procedimientos de mantenimiento vigentes.

## Alcance

Este manual cubre el desarrollo y el mantenimiento del proyecto; el uso de la aplicación por el jugador final se trata en el Manual de Usuario (@tab:t01-alcance). Rice XR funciona de forma completamente local en el visor Meta Quest: no utiliza servidor externo ni base de datos remota.

Tabla: Alcance del manual técnico {#tab:t01-alcance}

| Tema | Estado | Dónde se trata |
|---|---|---|
| Entorno Unity 6, OpenXR, Meta XR SDK y estructura del repositorio | Incluido | En el @sec:vision y el @sec:entorno |
| Arquitectura, bus de eventos, máquina de estados y navegación técnica | Incluido | En el @sec:arquitectura y el @sec:flujos |
| Catálogo de clases, modelo de datos local, interacción XR, UI Toolkit y narración | Incluido | En el @sec:subsistemas, el @sec:datos y el @sec:anexo-clases |
| Pipeline de contenido (de la foto en Blender al prefab jugable) y guías de extensión | Incluido | En el @sec:contenido, el @sec:recetas y el @sec:blender |
| Pruebas EditMode, compilación Android/IL2CPP, depuración y anexos | Incluido | En el @sec:pruebas-despliegue, el @sec:depuracion, el @sec:anexo-clases, el @sec:glosario y el @sec:blender |
| Uso de la aplicación por el jugador final | Otro manual | Manual de Usuario |
| Documentación interna de terceros (Unity, Meta XR SDK, DOTween) | Fuera de alcance | Documentación oficial de cada paquete |

> **Nota:** si el manual y el código difieren, prevalece el código del repositorio.

## Audiencia

El documento se dirige a desarrolladores de Unity que mantendrán o ampliarán el proyecto. Se asume conocimiento de C#, del ciclo de vida de `MonoBehaviour`, de ScriptableObjects y de prefabs. No se asume experiencia previa con el SDK de Meta, con UI Toolkit en espacio del mundo ni con el modelado de hojas en Blender; esos temas se explican en los capítulos y anexos correspondientes.

## Cómo leer este manual

El orden de los capítulos va de lo general a lo específico:

1. El @sec:vision y el @sec:entorno sitúan el sistema, el entorno y la estructura de carpetas. Son de lectura obligada antes de abrir el proyecto.
2. El @sec:arquitectura y el @sec:flujos explican la arquitectura, la máquina de estados y la navegación entre pantallas. Son la base para entender cualquier otro capítulo.
3. El @sec:subsistemas y el @sec:datos detallan la interacción XR, la interfaz, la narración, la persistencia y los datos de autoría. Se consultan según el subsistema que se vaya a tocar.
4. El @sec:contenido y el @sec:recetas contienen los procedimientos de contenido y mantenimiento. El @sec:pruebas-despliegue y el @sec:depuracion cubren pruebas, despliegue y depuración.
5. Los anexos ofrecen un mapa de clases y archivos fuente (@sec:anexo-clases), un glosario (@sec:glosario) y la guía paso a paso de modelado en Blender (@sec:blender).

Quien necesite corregir un defecto puntual puede ir directamente a la @sec:trampas y volver al @sec:arquitectura y al @sec:flujos para ubicar el flujo afectado.

## Convenciones

Símbolos, rutas, avisos y números de nivel siguen el mismo formato en todo el documento (@tab:t01-convenciones).

Tabla: Convenciones tipográficas y de numeración {#tab:t01-convenciones}

|Elemento|Convención|
|---|---|
|Símbolos de código|Se escriben en `código en línea`: clases (`GameFlowController`), métodos (`SpawnCurrentLevel()`), campos y eventos (`OnPlantSelected`).|
|Rutas|Relativas a la raíz del repositorio y en código en línea, p. ej. `Assets/RiceXR/Scripts/Flow/GameEventBus.cs`.|
|Llamadas|**Nota** para aclaraciones, **Importante** para reglas que deben cumplirse al configurar o modificar el proyecto y **Advertencia** para comportamientos o carencias del proyecto que provocan fallos o impiden publicarlo.|
|Niveles|El código numera los niveles por índice desde 0 (`levelIndex`, `tutorialLevelIndex`); la interfaz y el Manual de Usuario los numeran de 1 a 4. El nivel de índice 0 es «NIVEL 1: Tutorial» y el de índice 3, «NIVEL FINAL».|

Cuando un valor numérico (duración, distancia o escala) difiere entre `Assets/Scenes/Main.unity` y el valor por defecto del código, el manual indica ambos orígenes. En ejecución manda siempre el valor serializado en escena.
