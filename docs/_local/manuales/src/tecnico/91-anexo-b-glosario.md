# Anexo B: Glosario {#sec:glosario}

El manual combina vocabulario de Meta, de Unity y de Blender con términos propios del dominio (@tab:b-glosario).

Tabla: Glosario {#tab:b-glosario}

| Término | Significado |
|---|---|
| Anchor | Objeto de MRUK que representa una superficie o volumen real de la habitación; el juego solo ofrece planos sobre mesas, almacenamiento, camas y superficies «otro» |
| Base | Mesh `{hoja}.base` que permanece pegada al suelo cuando se arranca la hoja |
| Billboard | Orientación de un objeto hacia la cámara, con bloqueo en Y o libre |
| Bus de eventos | `GameEventBus`: canal estático síncrono por el que se comunican los sistemas |
| `Col` | Vertex color cuyo canal R es la máscara de viento de la hoja |
| `DiseaseCatalog` | ScriptableObject con las enfermedades del juego |
| `DiseaseDefinition` | ScriptableObject con id, textos y severidades de una enfermedad |
| `DiseaseSpot` | Mancha de una hoja: enfermedad, severidad y marcador |
| `FlowState` | Enum de estados de `GameFlowController` |
| FBX | Formato de modelo 3D exportado desde Blender |
| Hoja | Objeto agarrable con cero o más `DiseaseSpot` |
| Hoja sana | Hoja sin manchas (severidad 0) |
| IL2CPP | Backend de scripting que compila C# a código nativo |
| Interaction SDK | Parte del SDK de Meta para poke, agarre, rayo y gestos |
| `IActiveState` | Interfaz del SDK que expone un estado activo o inactivo |
| Lossy scale | Escala mundial resultante de la jerarquía de transformaciones |
| Marcador | `UIDocument` hijo de la hoja que señala la mancha |
| Migrador | `RiceXRMigration`: herramienta que regenera prefabs desde el FBX |
| MRUK | Mixed Reality Utility Kit de Meta; detecta el cuarto real |
| Nivel | Prefab con hojas y un número de plantas requeridas |
| Plano | Superficie azul interactiva sobre una superficie real |
| Poke | Pulsación por toque con el dedo (`PokeInteractable`). La admiten todos los paneles interactivos (UI Toolkit y uGUI) y el plano azul |
| Rayo | Interacción a distancia (`RayInteractable`) desde la mano o el mando. La admiten todos los paneles interactivos y el plano azul; las hojas solo se agarran de cerca |
| `RiceXR.Core` | Ensamblado de lógica pura, sin `UnityEngine` |
| Severidad | Valor de 0 a 9 del avance de la enfermedad en una hoja |
| Sesión | Partida completa, del menú al fin de sesión |
| `reveal` | Clase USS que activa la entrada escalonada de un elemento |
| Terreno flotante | Isla de pasto generada bajo las hojas |
| UXML y USS | Marcado y estilos de UI Toolkit |
| Vertex group | Grupo de pesos de vértices de Blender (aquí `Group`) |
