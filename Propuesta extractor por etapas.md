# Propuesta para el extractor por etapas

## 1. Carpeta de destino

Conservar el selector de carpetas de Windows como primer paso. Si ya hubo una exportación exitosa durante la sesión, abrirlo en esa carpeta. Cancelar en cualquier etapa cierra el flujo y conserva la última configuración exitosa. Los archivos se escriben al confirmar la vista final.

## 2. Nombre y tipo de sprite

Mostrar tres grupos cortos en una sola vista.

- **Nombre.** Validar con la regla actual de letras y números, empezando con una letra.
- **Modo gráfico.** Standalone, Dynamic Xtreme estático o Dynamic Xtreme dinámico. Standalone siempre usa gráficos estáticos. Si el proyecto tiene gráficos distintos por pose, se muestra el modo dinámico disponible. La conversión profunda a un juego de gráficos estáticos sería una operación aparte.
- **Familia e interacción.** Elegir Normal, Cluster o Extended y marcar **Usar Hitman Tool** independientemente del modo gráfico. Con Standalone + Hitman, la plantilla standalone debe publicar la pose y el flip que consulta Hitman, sin macros de Dynamic Xtreme.

Antes, un diálogo reúne los controles y devuelve las opciones en bloque.

```csharp
using var dialog = new ExtractResourcesDialog(
    isDynamic, lockedExportFlipX, lockedExportFlipY, banks, lastExportOptions);
if (dialog.ShowDialog(this) != DialogResult.OK)
    return;

SpriteExportOptions options = dialog.Options;
```

Después, una ventana comparte una selección entre las vistas. Los modos y el uso de Hitman se expresan por separado.

```csharp
enum GraphicsMode { Standalone, DynamicXtremeStatic, DynamicXtremeDynamic }

using var wizard = new SpriteExportWizard(project, lastExportOptions);
if (wizard.ShowDialog(this) != DialogResult.OK)
    return;

var request = wizard.Request; // Carpeta, modo, familia, Hitman, recursos y datos de PIXI.
var files = BuildExportFiles(request, project);
```

Atrás conserva lo escrito. Si se cambia una opción que deshabilita un recurso, el resumen final refleja el cambio. Por ejemplo, cambiar de Normal a Extended oculta los tweakers y retira el JSON de PIXI de la lista de archivos.

## 3. Recursos y opciones de Hitman

Mostrar casillas para SP1–SP4, paleta general, código y recursos del sprite. En Dynamic Xtreme dinámico aparece además la paleta binaria y su banco. Los volteos por eje se muestran junto al código. Si una animación requiere un eje, la casilla queda marcada y bloqueada.

Al marcar Hitman se muestran la exportación de hitboxes y sus callbacks guardados en el proyecto. En Normal también aparece la configuración por sprite de Hitman. Cluster y Extended pueden usar HitboxInfo y callbacks, mientras que el JSON de propiedades por sprite corresponde a Normal. [Formato de Hitman](<D:/Users/pndia/Documents/GitHub/HitmanToolSA1/SNESLab/es/Hitman_Tool_sprite_guide.wiki:170>)

Antes, cada propiedad usa un byte hexadecimal editable.

```csharp
overrides.Add(propertyName, hexText);
```

Después, un catálogo define cómo se edita cada propiedad conocida. El archivo sigue guardando los valores hexadecimales que Hitman espera.

```csharp
if (hitman.OverrideHitboxSystem)
    AddProperty("HitboxSystem", (byte)hitman.HitboxSystem);

if (hitman.OverrideVanillaEvents)
    AddProperty("VanillaEventMask", (byte)hitman.VanillaEvents);

void AddProperty(string name, byte value) =>
    overrides.Add(name, value.ToString("X2", CultureInfo.InvariantCulture));
```

| Propiedad | Control |
|---|---|
| `HitboxSystem` | Lista con deshabilitada, clipping de SMW, caja RAM de 8 bits, cajas por pose y caja RAM de 16 bits. |
| `SkipVanillaCarriedDraw` | Casilla para omitir el dibujo vanilla del sprite al cargarlo. |
| `VanillaEventMask` | Casillas por evento para recibir avisos. |
| `VanillaResponseMask` | Casillas por evento para permitir la respuesta vanilla. El aviso posterior de ítem es solo de la máscara de eventos. |
| Propiedades custom | Cargar definiciones de Hitman. Si la definición disponible solo contiene un byte inicial, mostrar un editor hexadecimal con su valor por defecto. |

Cada propiedad ofrece **Heredar**. Cuando se activa una modificación de máscara, se parte de los valores iniciales correspondientes y se pueden desmarcar bits. Ejemplo: avisar de la bola de fuego de Mario escribe `08` en la máscara de eventos si es el único evento. Desactivar solo su respuesta vanilla sobre el valor inicial `7F` escribe `77`. Las tablas de bits y la semántica se toman de la API local. [Propiedades y eventos](<D:/Users/pndia/Documents/GitHub/HitmanToolSA1/SNESLab/es/Hitman_Tool_ASM_API.wiki:54>)

## 4. Configuración de PIXI y confirmación

Diseñar una vista propia de Dyxen. La captura del CFG Editor sirve como lista de campos.

Para **Normal**, incluir grupos para clipping de objetos y sprites, página gráfica y paleta, interacción, comportamiento, muerte y reglas del nivel. Mostrar el byte resultante de cada grupo de solo lectura. Incluir `Act Like`, los dos extra property bytes, el número de extra bytes con ExtraBit apagado y encendido, y `AsmFile` precargado con el nombre exportado. Añadir previsualización de clipping. Los datos de Lunar Magic, como Display, Map16 y Collection, van en una sección opcional. Al importar un JSON existente, conservar los campos que el usuario no haya editado.

Actualmente el plan enumera el ASM y los recursos gráficos y de Hitman. Con la vista nueva, cuando se elija **Generar JSON de PIXI**, se añade un archivo Normal con el esquema que utiliza PIXI.

```csharp
if (request.GeneratePixiJson && request.Family == SpriteFamily.Normal)
{
    PixiSpriteConfig config = request.Pixi.WithAsmFile(request.Name + ".asm");
    files.Add(request.Name + ".json", SerializePixiConfig(config));
}
```

Un ejemplo del contenido que genera el editor se ve así. El exportador completo incluye los seis grupos y las demás propiedades de la configuración.

```json
{
  "$1656": {
    "Object Clipping": 1,
    "Can be jumped on": true,
    "Dies when jumped on": false,
    "Hop in/kick shell": false,
    "Disappears in cloud of smoke": false
  },
  "AsmFile": "Barrel.asm",
  "Additional Byte Count (extra bit clear)": 0,
  "Additional Byte Count (extra bit set)": 0
}
```

La estructura y los nombres de campo se contrastan con un JSON que ya consume PIXI. [Configuración de Ostro](<D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/sprites/SMB2Ostro/SMB2OstroAuto.json>)

Para **Cluster y Extended**, esta vista muestra el ASM y la sección de la lista PIXI que corresponde, `CLUSTER:` o `EXTENDED:`. En estas familias PIXI inserta el `.asm` directamente. Si el usuario conoce el número del sprite, se puede mostrar la línea para pegar en su lista. [Formato de la lista de PIXI](<D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/README.html:124>)

Antes de escribir, mostrar la carpeta, archivos y colisiones de nombres. Confirmar las sobrescrituras y guardar la selección en memoria tras una exportación exitosa. El JSON de configuración de PIXI y el `.hitman.json` son recursos distintos y se ven por separado en ese resumen.

## Ejemplos que guían la implementación

- **Barrel, Normal standalone sin Hitman.** Selecciona ASM, SP3 y JSON de PIXI. El resumen muestra el ASM, tablas de poses, SP3 y `Barrel.json`.
- **EyeRock, Normal dinámico con Hitman.** Selecciona código, paleta binaria, cajas por pose y aviso de bola de fuego. El resumen muestra los archivos de Dynamic Xtreme, Hitman y el JSON de PIXI si se eligió.
- **Platform, Cluster estático con Hitman.** Exporta ASM, DrawInfo e HitboxInfo. La vista final muestra su entrada bajo `CLUSTER:`.

Verificar el ida y vuelta entre etapas, la restauración de preferencias, los campos condicionados por familia y la lectura de los dos JSON por sus herramientas. La generación de ASM debe omitir todas las referencias a Hitman cuando su casilla está apagada. Probar por separado la ruta standalone con Hitman, que necesita una conexión nueva entre el dibujo y las tablas de interacción.
