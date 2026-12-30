# Anexo C: Guía paso a paso de modelado en Blender {#sec:blender}

Este anexo reúne el procedimiento operativo en Blender (etapas A a E del pipeline descrito en el @sec:contenido) para preparar fotografías, modelar la silueta, separar la base, hornear la máscara de viento `Col` y exportar el FBX consumido por `RiceXRMigration`.

## Preparación de la imagen

Una vez reunidas las fotografías, se recortan y se rotan para conservar únicamente la hoja. La @fig:t13-original muestra una fotografía sin procesar, en la que la hoja ocupa una fracción mínima del encuadre.

![Fotografía original: la hoja ocupa una parte pequeña de la imagen](../../assets/blender/blender-01.jpg){#fig:t13-original width=6}

Tras recortar y rotar la imagen hasta dejar solo la hoja, el archivo pasa de unos 4 MB a unos 900 KB (@fig:t13-recorte). El ejemplo muestra un archivo JPG para ilustrar la reducción de tamaño en disco, pero las hojas que llevan base deben guardarse como **PNG con fondo transparente**, porque el material de la base usa recorte por canal alfa (ver la @sec:materiales).

![Imagen procesada: solo la hoja, rotada en horizontal](../../assets/blender/blender-02.jpg){#fig:t13-recorte width=14}

## Llevar las imágenes a Blender

Las capturas corresponden a Blender 5.0.1. Los pasos son:

1. Con el cursor sobre la vista 3D, pulsar Shift + A y elegir Image y luego Mesh Plane (en la interfaz en español, «Imagen» y «Como planos»), como muestra la @fig:t13-add-plano. Esta opción crea un plano por imagen, con la proporción correcta.
2. Seleccionar todas las imágenes procesadas en el explorador y pulsar «Import Images as Planes» (@fig:t13-importar). Los valores por defecto del panel derecho son los usados en el proyecto.
3. Cada imagen queda como un plano en la escena (@fig:t13-escena).

![Menú Add, Image, Mesh Plane](../../assets/blender/blender-03.png){#fig:t13-add-plano width=13}

![Selección de las imágenes procesadas en el diálogo de importación](../../assets/blender/blender-04.png){#fig:t13-importar width=12}

![Planos de todas las imágenes dentro de la escena](../../assets/blender/blender-05.png){#fig:t13-escena width=13}

## Modelar la silueta de la hoja

Se selecciona el plano de la hoja que se desea editar y se pulsa Tab para entrar en modo de edición (@fig:t13-edicion). En modo de edición se activa Correct Face Attributes en el menú Options (@fig:t13-opciones) para mover la malla sin estirar la textura.

![Plano de la hoja en modo de edición](../../assets/blender/blender-06.png){#fig:t13-edicion width=5}

![Opción Correct Face Attributes activada](../../assets/blender/blender-07.png){#fig:t13-opciones width=8}

Para ajustar la malla a la forma de la hoja se usan estos atajos:

- Las teclas 1, 2 y 3 alternan entre vértices, aristas y caras.
- G mueve, S escala y R rota la selección.
- Ctrl + R (corte en bucle) o K (cuchillo) añaden cortes donde la malla deba imitar la curvatura de la hoja.

La @fig:t13-malla compara el plano original con la malla ya adaptada a la silueta, con cortes transversales cada cierto tramo.

![Plano original (izquierda) y malla adaptada a la silueta de la hoja (derecha)](../../assets/blender/blender-09.png){#fig:t13-malla width=6}

## Separar el tallo y la base

Una hoja modelada como una única malla se divide en dos objetos independientes: la **hoja** (la parte que se lleva el jugador) y la **base** (la parte inferior que permanece plantada en el suelo). Esta disposición permite el efecto de arranque en Unity. Los dos objetos son meshes distintos en Blender, y la base lleva el sufijo `.base`.

### Origen común

Antes de cortar, se coloca el origen. Se sitúa el cursor 3D en el centro inferior de la base y se usa Origin to 3D Cursor. El origen de la hoja y el de la base deben coincidir en ese punto (@fig:t13-origen), porque Unity usa el pivote como referencia de posición y rotación.

![Hoja con el origen situado en el centro inferior](../../assets/blender/blender-11.png){#fig:t13-origen width=6}

### Rasgado y separación

El procedimiento de corte es el siguiente:

1. En modo de edición, activar el modo de aristas (tecla 2).
2. Seleccionar la arista horizontal por donde se separará el tallo de la base. Se recomienda una zona baja del tallo, cerca de donde nace de la base, para mejorar el efecto de arranque.
3. Pulsar V (rip) y confirmar con clic derecho. La malla se divide en ese punto sin eliminar geometría y deja dos bordes independientes donde antes había uno (@fig:t13-rasgado).
4. Seleccionar toda la geometría con A, pulsar P y elegir By Loose Parts (@fig:t13-separar). Cada parte suelta pasa a ser un objeto.
5. Volver al modo objeto y comprobar que ambos objetos conservan el origen común.

![Hoja con cortes transversales y el cursor 3D en la base, lista para el rasgado](../../assets/blender/blender-12.png){#fig:t13-rasgado width=6}

![Menú Separate con la opción By Loose Parts](../../assets/blender/blender-13.png){#fig:t13-separar width=13}

Tras separar, se renombra cada objeto con la convención del @sec:contenido (`{hoja}` y `{hoja}.base`).

## Máscara de viento: vertex color Col

El movimiento de viento de la hoja se controla con una máscara por vértice. El shader `BurnLeaf_VR` lee el **canal R del vertex color `Col`**: 0 deja el vértice quieto y 1 lo mueve por completo. La base no lleva `Col` y además usa un material URP/Lit, de modo que el viento nunca la afecta.

El procedimiento es:

1. En Weight Paint, pintar un vertex group llamado exactamente `Group` sobre la malla de la hoja, con peso bajo cerca de la base (para que la hoja no se desprenda del suelo) y alto hacia la punta (@fig:t13-viento).
2. Con las hojas seleccionadas, hornear el grupo al atributo de color `Col` ejecutando el script de la consola de Python de Blender que se muestra a continuación.

![Weight Paint con el vertex group Group: azul en la base y rojo en la punta](../../assets/blender/blender-10.png){#fig:t13-viento width=13}

```python
import bpy
def bake(vg_name='Group', color_name='Col'):
    for o in bpy.context.selected_objects:
        if o.type != 'MESH': continue
        vg = o.vertex_groups.get(vg_name)
        if not vg: continue
        for a in list(o.data.color_attributes): o.data.color_attributes.remove(a)
        col = o.data.color_attributes.new(name=color_name, type='BYTE_COLOR', domain='CORNER')
        ws = [0.0]*len(o.data.vertices)
        for v in o.data.vertices:
            for g in v.groups:
                if g.group == vg.index: ws[v.index] = vg.weight(v.index)
        for l in o.data.loops:
            w = ws[l.vertex_index]; col.data[l.index].color = (w, w, w, 1.0)
        o.data.color_attributes.active_color = col
bake()
```

> **Nota:** el script solo procesa objetos que tengan el vertex group `Group`; las bases se omiten sin error. Si una hoja se exporta sin `Col`, el migrador solo registra un error en el log y genera igualmente el prefab, pero el viento no sigue la máscara pintada.

## Aplicar transforms y recalcular normales

Antes de exportar se aplican rotación y escala, pero **no la ubicación**, para conservar el origen en la base:

```python
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
```

Si algún objeto tenía escala negativa, hay que recalcular las normales en modo de edición con `bpy.ops.mesh.normals_make_consistent(inside=False)`; de lo contrario la cara visible queda invertida. Las hojas deben medir aproximadamente 0,9 m reales.

## Exportar el FBX

Se seleccionan todas las hojas y sus bases, y se abre File, Export, FBX (.fbx), como muestra la @fig:t13-exportar-menu.

![Menú File, Export, FBX con todas las hojas y bases seleccionadas](../../assets/blender/blender-14.png){#fig:t13-exportar-menu width=13}

En el diálogo de exportación (@fig:t13-exportar-opciones), seleccionar el modo de ruta `Copy` (con el icono de incrustar texturas activo) y limitar la exportación a los objetos seleccionados. El resto de opciones debe coincidir exactamente con la @tab:t13-fbx.

![Panel de opciones de exportación FBX en Blender](../../assets/blender/blender-15.png){#fig:t13-exportar-opciones width=7}

El archivo se guarda sobrescribiendo `Assets/RiceXR/Art/Models/<enfermedad>_v2.fbx` (por ejemplo `pyri_v2.fbx` o `ryncho_v2.fbx`). El FBX resultante contiene el mesh `{hoja}` con `Col` y el mesh `{hoja}.base` sin `Col`, a escala real.

> **Importante:** no se deben extraer materiales ni texturas manualmente desde el importador de Unity; `RiceXRMigration` fuerza `materialImportMode = None` y genera los materiales por código.
