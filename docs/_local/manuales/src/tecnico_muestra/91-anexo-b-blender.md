# Anexo B: Guía de modelado en Blender {#sec:blender}

Este anexo reúne el procedimiento operativo en Blender (tramo manual del @sec:pipeline) para preparar fotografías, modelar la silueta, separar la base, hornear la máscara de viento `Col` y exportar el FBX que consume `RiceXRMigration`.

## Preparación de la imagen

Las fotografías se recortan y rotan para conservar únicamente la hoja. La @fig:blender-original muestra una fotografía sin procesar, donde la hoja ocupa solo una fracción del encuadre.

![Fotografía original: la hoja ocupa una parte pequeña de la imagen](../../assets/blender/blender-01.jpg){#fig:blender-original width=6}

Tras recortar y rotar la hoja (@fig:blender-recorte), el archivo baja considerablemente de tamaño. El ejemplo está en JPG, pero toda hoja que lleve base debe guardarse como **PNG con fondo transparente**, porque el material de la base aplica recorte por canal alfa.

![Imagen procesada: solo la hoja, rotada en horizontal](../../assets/blender/blender-02.jpg){#fig:blender-recorte width=14}

## Llevar las imágenes a Blender

Las capturas corresponden a Blender 5.0.1:

1. Con el cursor sobre la vista 3D, pulsar `Shift + A` y elegir **Image → Mesh Plane** (@fig:blender-add-plano) para crear un plano por imagen con la proporción correcta.
2. Seleccionar todas las imágenes procesadas y pulsar **Import Images as Planes** (@fig:blender-importar) con las opciones por defecto.
3. Cada imagen queda dispuesta como un plano en la escena (@fig:blender-escena).

![Menú Add, Image, Mesh Plane](../../assets/blender/blender-03.png){#fig:blender-add-plano width=13}

![Selección de las imágenes procesadas en el diálogo de importación](../../assets/blender/blender-04.png){#fig:blender-importar width=12}

![Planos de todas las imágenes dentro de la escena](../../assets/blender/blender-05.png){#fig:blender-escena width=13}

## Modelar la silueta de la hoja

Seleccionar el plano y pulsar `Tab` para entrar en modo de edición (@fig:blender-edicion). Activar **Correct Face Attributes** en el menú **Options** (@fig:blender-opciones) para mover vértices sin estirar la textura.

![Plano de la hoja en modo de edición](../../assets/blender/blender-06.png){#fig:blender-edicion width=5}

![Opción Correct Face Attributes activada](../../assets/blender/blender-07.png){#fig:blender-opciones width=8}

Atajos principales para ajustar la silueta:

- `1`, `2` y `3` alternan entre vértices, aristas y caras.
- `G` mueve, `S` escala y `R` rota la selección.
- `Ctrl + R` (corte en bucle) o `K` (cuchillo) añaden cortes para acompañar la curvatura.

La @fig:blender-malla compara el plano original con la malla adaptada a la hoja.

![Plano original (izquierda) y malla adaptada a la silueta de la hoja (derecha)](../../assets/blender/blender-09.png){#fig:blender-malla width=6}

## Separar el tallo y la base

La malla se divide en dos objetos independientes: la **hoja** (la parte que se arranca y quema) y la **base** (la parte inferior que queda plantada en el terreno, con el sufijo `.base`).

### Origen común

Antes de cortar, situar el cursor 3D en el centro inferior de la base y aplicar **Origin to 3D Cursor**. Ambos objetos deben compartir ese pivote (@fig:blender-origen).

![Hoja con el origen situado en el centro inferior](../../assets/blender/blender-11.png){#fig:blender-origen width=6}

### Rasgado y separación

1. En modo de edición, activar selección de aristas (`2`).
2. Elegir una arista horizontal baja en el tallo, cerca de la base.
3. Pulsar `V` (*rip*) y confirmar con clic derecho para dividir la malla sin borrar geometría (@fig:blender-rasgado).
4. Seleccionar todo con `A`, pulsar `P` y elegir **By Loose Parts** (@fig:blender-separar).
5. Volver a modo objeto, verificar el origen común y renombrar ambos objetos con el prefijo de severidad (`{hoja}` y `{hoja}.base`).

![Hoja con cortes transversales y cursor 3D en la base, lista para rasgar](../../assets/blender/blender-12.png){#fig:blender-rasgado width=6}

![Menú Separate con la opción By Loose Parts](../../assets/blender/blender-13.png){#fig:blender-separar width=13}

## Máscara de viento: vertex color Col

El shader `Custom/BurnLeaf_VR` lee el **canal R del vertex color `Col`** (`0` fijo, `1` móvil). La base no lleva `Col` y usa `URP/Lit`, así que permanece quieta.

1. En **Weight Paint**, pintar un grupo de vértices llamado exactamente `Group` sobre la hoja: peso bajo en la base y alto hacia la punta (@fig:blender-viento).
2. Con las hojas seleccionadas, ejecutar este script en la consola de Python de Blender para hornear `Group` en `Col`:

![Weight Paint con el vertex group Group: azul en la base y rojo en la punta](../../assets/blender/blender-10.png){#fig:blender-viento width=13}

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

> **Nota:** el script omite sin error los objetos que no tienen `Group` (como las bases).

## Aplicar transforms y exportar FBX

Antes de exportar, aplicar rotación y escala **sin aplicar la ubicación** para conservar el pivote en la base:

```python
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
```

Si algún objeto tenía escala negativa, recalcular las normales con `bpy.ops.mesh.normals_make_consistent(inside=False)`. La altura real esperada de la hoja es de aproximadamente `0,9 m`.

Después, seleccionar todas las hojas y sus bases, abrir **File → Export → FBX (.fbx)** (@fig:blender-exportar-menu), limitar a los objetos seleccionados, usar las opciones exactas de la @tab:fbx (@fig:blender-exportar-opciones) y sobrescribir `Assets/RiceXR/Art/Models/<enfermedad>_v2.fbx`.

![Menú File, Export, FBX con todas las hojas y bases seleccionadas](../../assets/blender/blender-14.png){#fig:blender-exportar-menu width=13}

![Panel de opciones de exportación FBX en Blender](../../assets/blender/blender-15.png){#fig:blender-exportar-opciones width=7}

> **Importante:** no extraer materiales ni texturas manualmente desde Unity; `RiceXRMigration` los genera por código.
