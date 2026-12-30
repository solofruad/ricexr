# Pruebas, build y despliegue {#sec:pruebas-despliegue}

Este capítulo cubre las pruebas EditMode, la compilación para Meta Quest y la instalación en el visor.

## Pruebas {#sec:pruebas}

La lógica pura del proyecto vive en `RiceXR.Core` y se valida junto con pruebas de flujo en `Assets/Tests/EditMode/`, sin necesidad de visor para detectar regresiones.

### Ensamblado de pruebas

Las pruebas viven en `Assets/Tests/EditMode/` y forman el ensamblado `RiceXR.Tests.EditMode`. Su definición (`.asmdef`) establece:

- Referencias a `RiceXR.Core`, `UnityEngine.TestRunner` y `UnityEditor.TestRunner`, más `nunit.framework.dll` como referencia precompilada.
- Plataforma solo Editor y restricción de definición `UNITY_INCLUDE_TESTS`.
- **No referencia `Assembly-CSharp`.** Las pruebas que necesitan clases de runtime (los `MonoBehaviour` del juego) acceden a ellas por reflexión, con `Type.GetType("X, Assembly-CSharp")`. Por ello, la compilación no detecta un renombrado de esas clases.

El paquete de pruebas es `com.unity.test-framework` 1.6.0.

### Patrón: lógica pura en RiceXR.Core

El ensamblado `RiceXR.Core` tiene `noEngineReferences: true`: no puede usar `UnityEngine`. Todo lo que se quiera probar sin cargar una escena se extrae allí. Siguen este patrón `DiagnosisEvaluator`, `LeafSeverity`, `LeafSpawnPlan`, `GroundMeshBuilder` y `GuidancePlacement`. Los componentes de Unity actúan como adaptadores finos: por ejemplo, `GuidancePanelPlacer` traduce la cámara y el plano de Unity a los tipos de `GuidancePlacement`.

Para añadir lógica comprobable sin escena:

1. Escribir la clase estática o los structs en `Assets/RiceXR/Scripts/Core/`, con tipos propios (`GuidancePoint`, `GroundShape`) en lugar de `Vector3`.
2. Escribir las pruebas en `Assets/Tests/EditMode/` con NUnit.
3. Llamar desde el `MonoBehaviour` convirtiendo los tipos de Unity.

### Clases de prueba

La @tab:t15-tests enumera las siete clases de prueba, su número de métodos (y de casos cuando usan `[TestCase]`) y qué cubren.

Tabla: Clases de prueba y cobertura {#tab:t15-tests}

| Clase | Métodos (casos) | Cubre |
|---|---|---|
| `DiagnosisEvaluatorTests` | 11 (11) | Coincidencia exacta, margen, comodín (−1), `IsCorrect` con varias manchas, vacío y nulo |
| `DiseaseModelTests` | 8 (18) | `LeafSeverity` (prefijo del mesh), lista discontinua, comodín, margen, rango, `LeafSpawnPlan` |
| `DiagnosisFlowTests` | 2 (2) | Flujo real del selector y `BodyLeashedPanel` en Play Mode (`[UnityTest]`) |
| `GroundMeshBuilderTests` | 7 (7) | Contorno, vértices dentro de la huella, índices, orientación, semilla, muestreo |
| `GuidancePlacementTests` | 5 (14) | Panel fuera del volumen de juego y distancias de colocación |
| `InGameOptionsAndFlowTests` | 4 (4) | Parada de narración en pausa, regreso al menú sin reanudar, botón contextual de opciones y persistencia del marcador al cambiar de hoja en el tutorial (`[UnityTest]`) |
| `RoomAvailabilityTests` | 2 (3) | Origen de la habitación según la plataforma y cartel cuando no hay ninguna (`[UnityTest]`) |

Los casos concretos que comprueba cada clase son:

- **`DiagnosisEvaluatorTests`:** valida `Matches` (enfermedad y severidad exactas, margen, comodín que sigue comprobando la enfermedad) e `IsCorrect` (alguna mancha coincide).
- **`DiseaseModelTests`:** incluye casos parametrizados: `3Pyri (1)` da 3 y `0Pyri (3)` da 0; se rechazan las bases `.base`, `Pyricularia3`, `10Pyri (1)`, el texto vacío y el nulo. Comprueba que el comodín solo acepta valores disponibles y que `LeafSpawnPlan` garantiza el objetivo con muchos distractores y rechaza una configuración imposible.
- **`DiagnosisFlowTests`:** son dos `[UnityTest]` que entran en Play Mode. El primero recorre los pasos del selector, los fallos, los aciertos y las hojas sanas; el segundo comprueba la zona muerta y el giro en Y de `BodyLeashedPanel`.
- **`GroundMeshBuilderTests`:** comprueban que la malla del terreno flotante es válida, determinista por semilla y rechaza una huella vacía.
- **`GuidancePlacementTests`:** con la cabeza mirando a la mesa (también desde arriba), el panel queda fuera del volumen ampliado; con la cabeza lejos o mirando en otra dirección se conserva la colocación frontal; cerca de la mesa se respetan los límites de distancia.
- **`InGameOptionsAndFlowTests`:** cuatro `[UnityTest]` que verifican:
  1. `NarrationReproductor.Stop()` detiene y limpia la cola aunque esté pausado.
  2. «Regresar al menú» desde opciones en partida cierra sin reanudar y limpia el estado.
  3. El botón contextual de `OptionsController` alterna entre «Salir de la app» (`MainMenu`) y «Regresar al menú» (`InGame`).
  4. Soltar y agarrar otra hoja durante la pista del tutorial mantiene visible el marcador.
- **`RoomAvailabilityTests`:** comprueba que `RoomSourceSelector.ResolveSource` devuelve `Device` en el visor y conserva el origen configurado en el resto. Un `[UnityTest]` recorre la selección de plano sin habitación: el cartel aparece, se suspende con las opciones, se retira cuando la habitación llega o al volver al menú, y la voz no pide elegir un plano mientras tanto.

### Cómo ejecutar las pruebas

Desde el editor:

1. Abrir `Window > General > Test Runner`.
2. Elegir la pestaña EditMode.
3. Pulsar Run All o seleccionar una clase concreta.

Por línea de comandos:

```
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults resultados.xml
```

Los siete `[UnityTest]` de `DiagnosisFlowTests`, `InGameOptionsAndFlowTests` y `RoomAvailabilityTests` entran en Play Mode desde el ensamblado de editor, por lo que requieren un editor con gráficos; el resto se ejecuta sin escena.

> **Nota:** la interacción con el SDK de Meta (poke, agarre, gestos) solo se valida probando en un Quest.
