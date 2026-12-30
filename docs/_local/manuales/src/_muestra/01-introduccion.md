<!-- Comentario que debe ignorarse -->
# Introducción

Rice XR es una experiencia de **Realidad Mixta** para Meta Quest sobre el diagnóstico de enfermedades del arroz. Este texto contiene *cursiva*, `código en línea` y un [enlace externo](https://unity.com) para probar el formato en línea. Un párrafo más largo sirve para comprobar el justificado del cuerpo del documento: el jugador selecciona una superficie real, sobre ella aparecen hojas y debe diagnosticar cada una eligiendo enfermedad y severidad.

<!-- otro comentario
multilínea -->

## Alcance

### Objetivos

Los objetivos principales son:

- Enseñar a reconocer las enfermedades.
- Medir el tiempo y los fallos de cada sesión:
  - Tiempo por nivel.
  - Intentos fallidos.
- Guardar los resultados en el dispositivo.

Los pasos para iniciar una sesión son:

1. Abrir la aplicación.
2. Elegir **Iniciar Pruebas**.
   1. Seleccionar un plano.
   2. Esperar a que crezcan las hojas.
3. Diagnosticar cada hoja.

Una segunda lista numerada reinicia la cuenta:

1. Primer paso de otra lista.
2. Segundo paso de otra lista.

#### Detalle de nivel cuatro

Texto bajo un encabezado de cuarto nivel.

> **Nota:** Las manos y los mandos son excluyentes en esta versión.

> **Importante:** No se debe borrar la carpeta de datos durante una sesión activa.
>
> Este es un segundo párrafo dentro de la misma llamada.

> **Consejo:** Use el atajo de la tecla C en el editor para recorrer el flujo sin casco.

## Entorno visual

La @fig:blender-ref muestra una captura del entorno de modelado y la @fig:modelo-vista otra vista del mismo.

![Captura del entorno de modelado en Blender](../../assets/blender/blender-01.jpg){#fig:blender-ref width=7}

![Vista del modelo de la hoja](../../assets/blender/blender-03.png){#fig:modelo-vista}

# Arquitectura

El flujo general del juego se resume en la @fig:flujo y las clases principales en la @fig:clases. La @tab:eventos resume los eventos del bus.

```mermaid {#fig:flujo caption="Flujo general de una sesión de juego"}
flowchart LR
  A[Menú principal] --> B[Introducción]
  B --> C{¿Plano elegido?}
  C -- Sí --> D[Nivel]
  C -- No --> E[Selección de plano]
  E --> D
  D --> F[Fin de sesión]
```

```mermaid {#fig:clases caption="Clases principales del flujo"}
classDiagram
  class GameFlowController {
    +FlowState estado
    +TransitionTo(estado)
  }
  class SceneInteractionManager {
    +SpawnCurrentLevel()
    +DestroyCurrentLevel()
  }
  class GameEventBus {
    +PublishLevelStarted()
  }
  GameFlowController --> SceneInteractionManager
  GameFlowController ..> GameEventBus
```

## Código de ejemplo

```csharp
public static void PublishLevelStarted(int idx, int total, int required)
{
    OnLevelStarted?.Invoke(idx, total, required);
}
```

## Eventos del bus

Tabla: Eventos principales del bus de eventos {#tab:eventos}
| Evento | Firma | Publicador |
|---|---|---|
| `OnSessionStartRequested` | `bool skipPlaneSelection` | MainMenuController |
| `OnLevelStarted` | `int idx, int total, int required` | GameFlowController |
| `OnPlantSelected` | `bool isCorrect, int selected, int required` | DiseaseSelectionSystem |
