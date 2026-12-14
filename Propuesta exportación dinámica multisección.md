# Propuesta de exportación dinámica multisección

Al elegir **Dynamic Xtreme Dynamic**, Dyxen recogerá los gráficos de todos los tiles que dibuja cada pose. El exportador podrá agrupar los gráficos que se repiten entre poses en secciones independientes y cargar solo las secciones que corresponden a la pose activa. Esto incluye proyectos estáticos y poses que mezclan tiles estáticos con tiles del Sprite Ripper.

## 1. Resolver de dónde salen los gráficos

Actualmente `PackPose` decide qué datos leer a partir de la página del tile y de si el frame es dinámico. Después crea un bloque gráfico completo para cada pose.

```csharp
byte[] source = tile.SP == TileSP.SP01
    ? sp12
    : frame.Dynamic ? frame.GFX : sp34 ?? frame.GFX;
```

La ruta propuesta resolvería el origen de cada tile antes de agruparlo.

```csharp
var poses = frames.Select(frame => frame.Tiles
    .Select(tile => ResolveGraphic(frame, tile, sp12, sp34))
    .ToArray()).ToArray();

var sections = BuildSections(poses);
var layout = PackSections(sections, poses);
WriteDynamicXtreme(layout);
```

- **SP1/SP2 globales** se leen de los gráficos globales del proyecto.
- **SP3/SP4 globales** se leen del banco global correspondiente. El exportador podrá leerlo aunque no se haya marcado la casilla para guardar ese SP como un archivo separado.
- **Gráficos del ripper** se leen del bloque de la pose a la que pertenecen, usando el código dentro de ese bloque.
- La página de OAM no basta para distinguir SP3/SP4 global de gráficos de una pose. Si el editor ofrece ambos orígenes dentro de una misma pose, el tile debe conservar un origen explícito al colocarlo, copiarlo y guardarlo. Para los `.dyx` anteriores se interpreta SP1/SP2 como global y SP3/SP4 según la regla que usaba su versión. No hay información suficiente para recuperar automáticamente un origen que un archivo anterior nunca guardó.

La identidad de un gráfico se calcula con el tamaño y sus bytes 4bpp sin aplicar los flips del tile. Así, dos poses pueden compartir el mismo gráfico aunque cambien el código de origen, la posición, la paleta o el flip. Dos poses que usan el mismo número de tile con bytes distintos conservan gráficos separados. Los atributos de dibujo viajan por separado.

## 2. Cómo se forman las secciones

[GraphicTablesSeparator](<D:/Users/pndia/Documents/GitHub/DynamicXDynamicRoutines/GraphicTablesSeparator/GraphicTablesSeparatorLibrary/GetDynamicSections.cs>) ya aplica la idea que conviene portar: agrupa por las poses que usan un gráfico, aprovecha los huecos de 8×8 y reúne grupos que se usan en momentos distintos. Dyxen puede trabajar directamente con sus poses y tiles:

1. **Construir grupos por uso.** Para cada gráfico se registra el conjunto de poses que lo usa. Los gráficos con el mismo conjunto forman un grupo. Por ejemplo, si la base y el eje de una plataforma aparecen en las poses 0, 1 y 2, entran en el mismo grupo.
2. **Aprovechar los cuadrantes de 16×16.** Si los datos de un tile de 8×8 son iguales a los de un cuadrante de un 16×16 que su sección ya necesita en esa pose, el de 8×8 usa el código del cuadrante. Los 8×8 restantes se empacan de cuatro en cuatro. Al juntar grupos pequeños con usos distintos, se acepta la fusión solo si reduce el costo estimado y cabe en la pose. Se comprueba cada pose afectada, porque un ahorro de espacio en el archivo podría aumentar la VRAM residente.
3. **Combinar variantes excluyentes.** Si dos grupos nunca se necesitan a la vez, pueden formar variantes de la misma sección. Por ejemplo, los gráficos de alas arriba y alas abajo son dos variantes de una sección. Si sus conjuntos de uso se cruzan, hace falta soportar ambas a la vez, en secciones diferentes o juntas en una variante que incluya los dos grupos.
4. **Empacar y reasignar códigos por variante.** Cada 16×16 ocupa cuatro celdas SNES y sus cuadrantes quedan en los códigos locales `t`, `t+1`, `t+$10` y `t+$11`. Se genera el mapa de gráficos a códigos para cada variante. Para cada fragmento dibujado se remapean solo los códigos, conservando offsets, tamaños, pivote, flips y atributos que admite la rutina de Dynamic Xtreme.
5. **Verificar el orden de dibujo.** Si los tiles aparecen intercalados entre secciones, el DrawInfo de la pose se divide en tramos consecutivos y el ASM dibuja esos tramos en el orden original. Dos tramos de la misma sección reutilizan la misma carga. Si la separación multiplica las llamadas de dibujo sin aportar un ahorro razonable, se mantiene esa pose en una sola variante. Se comprueba el orden efectivo en OAM con tiles superpuestos.
6. **Comparar con el exportador actual.** Se registran bytes gráficos, VRAM de la pose más grande, bytes que cambian entre poses y número de solicitudes y llamadas de dibujo. Si se puede exportar en una sola sección y la separación no aporta una mejora, se conserva la rutina compacta. Si una variante supera un límite de Dynamic Xtreme, se intenta dividirla respetando el orden y se indica la pose si ni así cabe.

Una sección identifica un grupo de gráficos con variantes intercambiables. Un tramo identifica una llamada de dibujo. Una pose puede tener varios tramos de la misma sección o saltarse una sección entera.

## 3. Ejemplo de un sprite mixto

El [ejemplo de Guardian](<D:/Users/pndia/Documents/GitHub/SMWControlib/Ejemplo exportación dinámica con tres secciones.md>) muestra los archivos completos de gráficos y dibujo, y el ASM propuesto para preparar y dibujar tres secciones.

Supongamos que la base está formada por dos tiles globales de 16×16. Cada pose muestra además un tile de 16×16 del ripper, y la pose 2 agrega una chispa global de 8×8.

| Pose lógica | Base | Cabeza | Chispa |
| --- | --- | --- | --- |
| 0 | S0, variante 0 | S1, variante 0 | — |
| 1 | S0, variante 0 | S1, variante 1 | — |
| 2 | S0, variante 0 | S1, variante 2 | S2, variante 0 |

Si las tres cabezas tienen gráficos distintos, las poses completas almacenan 1.184 bytes útiles de gráficos. El reparto anterior almacena 672 bytes útiles antes del relleno de los BIN. Al pasar de pose 0 a 1 se mantiene la base y se solicita la variante nueva de la cabeza. Cambian 128 bytes útiles de gráficos cuando la variante aún no está en caché. La pose 2 añade la solicitud de 32 bytes útiles para la chispa. La memoria residente seguirá contando los tres componentes mientras estén en uso.

### Archivos que genera Dyxen

- **`DynamicXtreme/Example.dynamicinfo` y `Example.bin`.** Un recurso dinámico con las variantes numeradas consecutivamente. El BIN empaqueta todas las variantes en el orden de los IDs. Puede empaquetarse un solo BIN si compensa el relleno. El ejemplo de Guardian emite un juego de archivos por sección, como las referencias, para que se vea de dónde salen sus IDs. El formato actual admite tamaños parciales de un bloque.
- **`DynamicXtreme/Example.drawinfo`.** Una entrada por tramo de dibujo distinto, con índice separado del recurso gráfico. Distintas poses pueden usar la misma variante de VRAM con distinta geometría. Se agrupan selectores iguales cuando el archivo lo permite.
- **`Example.asm`.** Tablas que asignan a cada pose lógica sus solicitudes de gráficos y sus llamadas de dibujo. Las directivas de inclusión siguen apuntando al DrawInfo y al DynamicInfo.
- **Hitman y paletas.** Hitman sigue usando el índice de pose lógica, con una sola interacción por sprite. La asignación de paleta se ejecuta una vez y su resultado se utiliza en los tramos compatibles. Si el sprite necesita varias paletas en sus tiles y se activa paleta dinámica, se valida esa combinación antes de exportar.

Para el ejemplo, el DynamicInfo tendría este orden. Los sufijos de tamaño y el formato del BIN se mantienen conforme al [formato de Dynamic Xtreme](<D:/Users/pndia/Documents/GitHub/Dynamic-X/docs/SNESLab/es/Dynamic_Xtreme_files_and_formats.wiki:443>).

```text
PosesGraphics:
    Example.bin

NumberOf16x16TilesPerPose:
    .Pose0 2
    .Pose1..3 1
    .Pose4 0q
```

Cada sección tiene un ID base gráfico y un ID base de dibujo. Sus mapas guardan offsets de 8 bits, indexados por la pose lógica. Solo se suma la base en 16 bits al obtener el ID que se pasa a Dynamic Xtreme. Para el ejemplo, los índices globales del BIN anterior dejan la base en el gráfico 0, las cabezas desde el 1 y la chispa en el 4.

```asm
!HeadGraphicsBase = !DynamicPoseIDExample001
!SparkGraphicsBase = !DynamicPoseIDExample004

HeadGraphicOffsets:
    db $00,$01,$02

SparkGraphicOffsets:
    db $FF,$FF,$00
```

Una sección fija omite el mapa y usa su ID base. Si el offset coincide con la pose, se usa el índice directamente. `$FF` señala ausencia cuando hay hasta 255 variantes. Si se necesitan los 256 offsets y la sección puede estar ausente, se emite la presencia aparte. Con este esquema se puede mover una sección a otro rango consecutivo cambiando su base. El orden de emisión del DynamicInfo y DrawInfo debe coincidir con los offsets.

## 4. Carga y dibujo en el juego

Se adopta el esquema de [Guardian](<D:/Users/pndia/Documents/GitHub/SMWControlib/Ejemplo exportación dinámica con tres secciones.md>), basado en MechaKoopa y Metall. Cada sección guarda su hash por instancia. La sección principal aprovecha el estado de Dynamic Xtreme. Las secundarias fijas solo guardan su hash. Las variables adicionales se asignan según las tablas libres de la familia de sprite.

`DynamicManagement` compara la pose solicitada con la confirmada. Respalda cada sección al llegar a ella y restaura solo los respaldos que alcanzó a guardar si falla una carga. Renueva los timers al final con los hashes definitivos. La carga consulta el mapa gráfico de cada sección con `PoseIndex`. `Draw` consulta su mapa de DrawInfo con `LastPoseIndex` y hace las llamadas en el orden de los tramos originales. Hitman recibe una pose lógica confirmada. El RenderBox cubre la unión de los tramos.

## Comprobación

Antes de generar el ASM final, Dyxen calcula el desplazamiento en bytes de cada salto local desde la instrucción siguiente. Emite `BRA` si el desplazamiento desde el final del propio `BRA` está entre −128 y +127 y el destino permanece en el mismo banco. Si queda fuera de ese rango y sigue dentro del banco, emite `JMP`. Esto se aplica a cada salto hacia `.UseLast` de forma independiente.

El cálculo usa los tamaños de instrucción según M y X y las expansiones de macro que el generador pueda determinar. Si una expansión depende de la instalación y su tamaño no se conoce, se conserva `JMP`. Para resolver cambios de tamaño entre saltos se parte de instrucciones largas y se repite el cálculo hasta que las posiciones se estabilicen. Si hay un salto condicional fuera de alcance, se invierte la condición para saltar por encima de un `JMP`. Se verifica el rango final al ensamblar.

- Exportar un proyecto estático, uno dinámico puro y una pose mixta. Comparar los bytes decodificados para cada tile con los del proyecto, incluyendo códigos iguales de distintos orígenes, cuadrantes 8×8 y flips.
- Pasar los archivos por el lector de Dynamic Xtreme. Ensamblar y probar las tres familias, comprobando el orden de OAM, el pivote, la pose de Hitman y la transición cuando se agota el presupuesto de transferencia.
- Comparar con la exportación actual usando al menos una animación con partes compartidas y otra sin gráficos compartidos. Reportar por separado tamaño del BIN, ocupación máxima, bytes transferidos y llamadas de dibujo.
