# Propuesta de importación Load From Sprite

Agregar **File → Load From Sprite…**. El usuario elige la carpeta del sprite con el selector de Windows. Dyxen busca recursivamente los archivos por extensión y crea un proyecto editable a partir de ellos.

## Archivos y modos aceptados

| DrawInfo | HitboxInfo | DynamicInfo | Resultado |
| --- | --- | --- | --- |
| Uno, con todas las poses estáticas | Opcional | Ninguno | Proyecto estático |
| Uno, con todas las poses dinámicas | Opcional | Uno | Proyecto dinámico |
| Faltante o duplicado | Duplicado | Duplicado o incompatible con el DrawInfo | No es posible cargar el sprite |

Se requiere un `.drawinfo`. El `.hitboxinfo` es opcional. El `.dynamicinfo` es obligatorio para poses dinámicas. Un DrawInfo que mezcla poses estáticas y dinámicas se rechaza. La búsqueda incluye subcarpetas y compara extensiones sin distinguir mayúsculas.

Los lectores expanden listas y rangos de poses. En modo dinámico se exige que DrawInfo y DynamicInfo tengan el mismo número de poses. Si hay HitboxInfo y su conteo difiere, Dyxen abre los gráficos y muestra «El HitboxInfo no calza así que no se pudo cargar». Si los nombres identifican índices explícitos, se comprueban y se ordenan por índice para evitar que un selector como `Pose[0,2]` empareje la pose 2 con la hitbox 1. Para los nombres legacy sin índice explícito se usa el orden que devuelve el lector oficial. Se mantienen las poses que el lector devuelve con cero hitboxes.

En caso de error, mostrar **«No es posible cargar el sprite»** y debajo la causa. Por ejemplo, «Se encontraron dos archivos .drawinfo» o «DrawInfo tiene 12 poses y DynamicInfo tiene 11». Si la importación falla o se cancela, se conserva el proyecto abierto.

## Incorporar los lectores oficiales

Referenciar `DynamicXtremeLibrary` y `HitmanFormatReader` como dependencias de Dyxen. Usar las versiones de los repositorios indicados y distribuir sus DLL y dependencias transitivas con la aplicación. Evitar rutas absolutas en el proyecto. En desarrollo, las referencias pueden apuntar a los repositorios vecinos mediante rutas relativas.

- **Dynamic Xtreme** aporta `ReadInfo.ReadDrawInfo`, `ReadInfo.ReadDynamicInfo` y `DynamicInfo.GetPosesData`. Usar la versión actual del lector, que ya corrige la lectura de gráficos al cruzar una fila del BIN. Pasar al lector la carpeta del DynamicInfo para resolver sus recursos y un directorio temporal para las conversiones. [Lector de Dynamic Xtreme](<D:/Users/pndia/Documents/GitHub/Dynamic-X/DynamicXtremeLibrary/Readers/ReadInfo.cs:143>)
- **Hitman Tool** aporta `HitboxInfoReader.ReadHitboxInfo`. El mismo método admite los formatos legacy y seccionado y devuelve las poses y la geometría ya resueltas. [Lector de Hitman](<D:/Users/pndia/Documents/GitHub/HitmanToolSA1/HitmanFormatReader/HitboxInfoReader.cs:18>)

La integración de Dyxen se limita a buscar archivos, validar su relación y convertir los objetos ya leídos al modelo del editor. Cada lector sigue interpretando su propio formato.

Antes, **File → Load** abre un `.dyx` y aplica el proyecto deserializado.

```csharp
ProjectContainer project = ProjectContainer.Deserialize(path);
```

Después, **Load From Sprite** construye un proyecto en memoria y usa el mismo camino de aplicación que Load.

```csharp
var files = FindSpriteResources(folder);
var draw = dxReader.ReadDrawInfo(files.DrawInfo, 0, out bool drawValid);
var hitboxes = files.HitboxInfo == null ? null : HitboxInfoReader.ReadHitboxInfo(
    File.ReadAllText(files.HitboxInfo), files.HitboxInfo);

var dynamicInfo = ReadOptionalDynamicInfo(dxReader, files.DynamicInfo);
var poses = ValidatePoseMapping(files, draw, drawValid, hitboxes, dynamicInfo);
var importedProject = ConvertToProject(poses, dynamicInfo, graphics);
ApplyProject(importedProject);
```

`ReadOptionalDynamicInfo` llama al lector oficial y comprueba su resultado. `ConvertToProject` prepara los frames, sus gráficos y cajas antes de cambiar la UI. El proyecto importado queda listo para guardar con **Save As** en formato `.dyx`.

## Convertir las poses al editor

- **Dibujo**. Crear los tiles con el código, posición, tamaño, paleta, prioridad y flips que devuelve DrawInfo. Usar los valores predeterminados de Dynamic Xtreme cuando una tabla es opcional. Conservar los offsets espejados explícitos cuando difieran de lo que genera un pivote común. Si es necesario, el modelo del editor conserva esos overrides por tile.
- **Hitboxes**. Asociar cada pose a las cajas que le asigna Hitman, incluyendo las poses vacías. Conservar geometría normal y espejada y callbacks reconocidos por el editor. Los offsets se convierten de los words al valor con signo que usa Dyxen. Si el archivo define espejos distintos al pivote común, conservar los offsets explícitos en el modelo, sin adivinarlos.
- **Gráficos dinámicos**. Usar los datos que devuelve Dynamic Xtreme para cada ID lógico. Colocar sus chunks en el layout que usa la grilla de Dyxen, conservando los códigos de tile o remapeándolos juntos con sus datos cuando haga falta una representación distinta. Si los datos del sprite superan una capacidad del editor, indicar qué pose la supera.
- **Gráficos estáticos**. DrawInfo trae códigos de tile, así que el arte debe salir de sus bancos SP. Buscar los archivos binarios exportados para ese sprite, por ejemplo `PlatformSP3.bin`. Si los bancos usados no se pueden identificar, ofrecer elegirlos en el mismo flujo de importación. Si se cancela, conservar el proyecto abierto.
- **Pivote**. Usar el pivote declarado cuando se pueda recuperar del objeto del lector. Para diferencias por pose o por caja, conservar la geometría normal y espejada que devuelve cada lector. Usar el pivote inicial de Dyxen de `8,8` donde no haya datos de pivote ni de espejo que conservar.

La correspondencia es **una pose lógica por cada índice**. Los recursos de un sprite multisección pueden necesitar los mapas de su ASM para asociar poses de dibujo, gráficos e hitboxes. Esta importación no deduce esos mapas. Si los archivos no cumplen la relación uno a uno, se rechazan, aunque aparezcan en la misma carpeta. El flujo tampoco reconstruye animaciones que solo estén definidas en ASM.

## Casos de comprobación

- `Barrel/` contiene un DrawInfo estático de cinco poses, un HitboxInfo de cinco poses y sus bancos SP. Se abren cinco frames en modo estático.
- `Eye/` tiene DrawInfo y DynamicInfo de tres poses en `DynamicXtreme/` y HitboxInfo de tres poses en `HitmanTool/`. Se cargan las tres poses dinámicas. Si la segunda no tiene hitboxes, queda vacía.
- Un DrawInfo declara `Pose[0,2]` y luego `Pose1`. La carga conserva el orden lógico 0, 1, 2 y cada caja queda en su pose.
- Un segundo DrawInfo en una subcarpeta, una mezcla de modos o un desacuerdo entre DrawInfo y DynamicInfo produce el mensaje de error y deja intacto el proyecto abierto. Con HitboxInfo ausente se abre el proyecto sin cajas. Con HitboxInfo de un conteo distinto se abre sin cajas y se muestra el aviso.
- Un archivo dinámico con un tile situado al cruzar una fila del BIN conserva sus bytes. Un proyecto guardado como `.dyx` conserva gráficos, hitboxes y flips al reabrirse.
