# Crear una nueva hoja desde cero

## Procesar imágenes

Una vez se tienen las imágenes que se consideran adecuadas de la enfermedad, lo más recomendable es cortarlas y rotarlas para ocupar el menor espacio posible. Por ejemplo, si se tiene la siguiente imagen:

![blender-01](blender-01.jpg)

Se desea cortar ya que contenido de valor (la hoja) solo ocupa una pequeña parte de toda la imagen. Debido a esto se recomienda cortar y rotar lo necesario para que solo quede la hoja. Esto es más que nada por fines de optimización del procesamiento de las texturas y reducción del peso de la app final. En este caso, la hoja quedo asi ya procesada, pasando de ~4MB a ~900KB:

![blender-02](blender-02.jpg)

## Llevar imágenes a Blen

Una vez procesadas las imágenes, se hacen los siguientes pasos en blender.

1. Dar en shift + A para abrir el panel de creación y se va a “Imagenes” y luego “Como planos…”. Esto lo que hará es traer todas las imágenes como mallas, más específicamente planos.

![blender-03](blender-03.png)

2. Se busca la carpeta con las imágenes procesadas, se seleccionan todas y se importan.

![blender-04](blender-04.png)

3. Al hacer esto, todas las imágenes ya quedaran en blender.

![blender-05](blender-05.png)

## Crear hoja

Seleccionamos la hoja que queramos editar y le damos a TAB para entrar en modo edición.

![blender-06](blender-06.png)

En modo edición, se recomienda activar esta opción la cual permitirá modificar la malla, sin que la imagen se vea estirada:

![blender-07](blender-07.png)


Para realizar las modificaciones recomiendo usar estos atajos.

- Con las teclas 1, 2 y 3, podremos alterar si modificar vértices, bordes o caras respectivamente.

- Para manipular la malla (verticas, caras, bordes), se hace con: G para mover, S para escalar y R para rotar.

- Con Ctrl + R o con el cuchillo (el atajo es K), haremos cortes donde consideremos necesarios para hacer que la malla imite la forma de la hoja.

Esos atajos nos servirán para imitar lo más posible la forma de la hoja.

![blender-09](blender-09.png)

![blender-10](blender-10.png)

## En Blender

Cuando se trabaja con un modelo de hoja creado como una única malla, se opta por dividirlo en dos objetos independientes como detalle, el tallo y la base, para poder implementar efectos de arranque en Unity donde el tallo es arrancado mientras la base permanece plantada en el suelo.

![blender-11](blender-11.png)

*Texto de la imagen:* El origen de los dos objetos (el tallo y la base) deben estar en el mismo punto, es decir, en el centro inferior de la base. / Base / Tallo / El tallo y la base son dos objetos (meshes como se llama en Blender) separados. Es necesario esta disposición para darle un efecto más apropiado en Unity.


### Establecer el origen del objeto

Antes de realizar cualquier modificación, es importante configurar correctamente el punto de origen del objeto. Con el objeto seleccionado en modo edición, se posiciona manualmente en la base inferior del modelo usando "Origin to 3D Cursor" tras colocar el cursor en dicho punto.

El origen debe quedar situado en la base del objeto y centrado horizontalmente. Esto es porque Unity utilizará este punto de pivote como referencia de posición y rotación para cada objeto exportado.

### Entrar al modo de edición

Selecciona el objeto y pulsa Tab para entrar al modo de edición. En modo de selección de Edges (aristas), que se activa pulsando 2 o desde los iconos de selección en la barra de herramientas superior.

### Seleccionar la arista de corte

Selecciona la arista horizontal por donde desea separar el tallo de la base. Se recomienda que este corte se realice en una zona baja del tallo, cerca de donde éste nace de la base, para que el efecto de arranque quede mejor.

Haz clic sobre la arista deseada para seleccionarla.

Con la arista seleccionada, presionar V para ejecutar la operación de rasgado. Esta herramienta divide la malla en ese punto sin eliminar la geometría, creando dos bordes independientes donde antes había uno solo. Con clic derecho realiza el corte y mantiene en el mismo lugar la geometria.

![blender-12](blender-12.png)

### Separar en dos objetos con P

Una vez realizado el rasgado, se selecciona toda la geometría con A. A continuación, con P para abrir el menú de separación y elige "By loose parts". Esto convertirá la selección en un objeto independiente dentro de la escena.

![blender-13](blender-13.png)

### Verificar los orígenes antes de exportar

Antes de exportar a Unity, comprobar que cada uno de los dos objetos tiene su origen correctamente posicionado. Vuelve al modo objeto y ajusta los orígenes individualmente si es necesario, ya que Unity usará estos puntos como pivotes para las animaciones y scripts.

### Exportar

Una vez la/s hoja/s estén terminadas, es hora de exportarlas. Para ello seleccionaremos los objetos deseados para exportarlos y haremos lo siguiente.

![blender-14](blender-14.png)

*Texto de la imagen:* 1 / 2 / 3 / 4


1. Se seleccionan todas las hojas (con su tallo y base) que se quieran exportar

2. Darle en File/Archivo

3. Darle en Export/Exportar

4. Seleccionar en FBX (.fbx)

Posteriormente en las opciones de importación se selecciona una carpeta adecuada y un nombre adecuado para los modelos que se quieren exportar. Las siguientes opciones serán las adecuadas para exportar los modelos junto a sus texturas correspondientes.

![blender-15](blender-15.png)

*Texto de la imagen:* Seleccionar modo Copy / Activar estos recuadros / Finalmente exportar


## En Unity

Una vez obtenido el .fbx, este es arrastrado a la siguiente ruta en Unity.

![blender-16](blender-16.png)


Posteriormente para obtener los materiales es necesario hacer los siguientes pasos:

![blender-17](blender-17.png)

*Texto de la imagen:* Seleccionar el .fbx


Se extraen las texturas en la siguiente ruta:

![blender-18](blender-18.png)

