# Propuesta para el extractor de Dyxen

## Flujo

1. Elegir la carpeta con el selector de carpetas de Windows.
2. Escribir el nombre. Debe empezar por una letra ASCII y contener solo letras y números. `EyeRock29` es válido. `29EyeRock`, `Eye Rock` y `Eye_Rock` muestran un error junto al campo.
3. Elegir SP1, SP2, SP3, SP4, paleta general `.pal` y código `.asm` mediante casillas independientes. En proyectos dinámicos se añade **Paleta del sprite (.bin)**.
4. Si se marcó código, mostrar el modo y elegir el tipo. **Standalone** aparece deshabilitado. **Dynamic Xtreme + Hitman** es el modo disponible para proyectos estáticos y dinámicos. Se elige **Normal**, **Cluster** o **Extended**.
5. Elegir volteo horizontal y vertical. Si una animación ya requiere un eje, se muestra marcado y bloqueado. En modo integrado se muestran las opciones de Hitman que correspondan al tipo.
6. Revisar la lista de archivos y pulsar **Exportar**. Las opciones de código quedan registradas para el generador. Si algún archivo se va a sobrescribir, confirmarlo antes de escribir.

## Qué cambia en el código

### Validación y opciones del formulario

Antes, el nombre se filtraba y el exportador podía cambiarlo otra vez. El formulario pasaba las selecciones mediante campos estáticos.

```csharp
ProjectName = projname;
DialogResult = DialogResult.OK;

// En el exportador
if (name.Length == 0 || char.IsDigit(name[0])) name = "Sprite" + name;
```

Después, el formulario conserva el nombre literal y devuelve una selección para esta exportación. El botón permanece deshabilitado si el nombre es inválido o no hay archivos seleccionados.

```csharp
bool validName = Regex.IsMatch(name.Text, @"\A[A-Za-z][A-Za-z0-9]*\z");
accept.Enabled = validName && HasSelectedResources();

var options = new ExportOptions(name.Text, selectedResources, mode, spriteType,
    flipX, flipY, selectedHitmanProperties);
```

### Alcance de esta etapa

El menú conserva la casilla **Código (.asm)** y recoge el tipo, los volteos, el uso de hitboxes y los valores de propiedades. El exportador genera los recursos que correspondan a esa selección. La actualización de las plantillas y rutinas ASM para cada combinación queda para la siguiente etapa. Se conserva la plantilla ASM vigente para Normal con hitboxes. Para Cluster, Extended y Normal sin hitboxes, el menú genera los recursos seleccionados e indica que su plantilla ASM queda pendiente.

| Selección | Recursos |
|---|---|
| SP1–SP4, paleta general | Un archivo por cada SP seleccionado y la paleta general en formato `.pal`. |
| Código, proyecto estático | `.drawinfo` con tiles estáticos y los recursos de Hitman seleccionados. |
| Código, proyecto dinámico | `.drawinfo`, `.dynamicinfo`, gráficos por pose en `.bin` y los recursos de Hitman seleccionados. |
| Paleta binaria del sprite | Un archivo `NombrePalette.bin` con el banco elegido. Con DynamicInfo, se declara también en `Palettes:`. |

Se puede marcar **Hitboxes** para Normal, Cluster y Extended. Al marcarlo se genera `.hitboxinfo`. Para **Normal**, se muestran las propiedades por sprite que Hitman tenga disponibles. Solo se escriben en `.hitman.json` los valores que se eligió sobrescribir. Los ejes habilitados generan sus pivotes en DrawInfo y HitboxInfo.

Standalone queda para una etapa posterior, limitada a sprites estáticos. Ahí se evaluará una librería de Dyxen independiente de Dynamic Xtreme.

### Paleta binaria del sprite dinámico

Antes se podía guardar la paleta general con `ColorPalette.SaveGlobalPalette()`. La casilla nueva exporta el banco de colores del sprite por separado.

```csharp
if (options.Resources.HasFlag(ExportResources.SpritePalette))
{
    byte[] palette = EncodeBgr555(spritePalette, firstColor: 1, colorCount: 15);
    plan.AddFile(options.Name + "Palette.bin", palette);
}
```

Cada color ocupa dos bytes en orden bajo–alto. Por ejemplo, rojo puro se escribe como `1F 00`. El archivo completo ocupa 30 bytes y omite el índice 0, reservado para transparencia. El formulario muestra qué banco se va a exportar y deja elegir uno si se usan varios. Si también se exporta el ASM dinámico, se registra el archivo en `Palettes:`. La rutina que asigna el banco al sprite queda para la etapa de ASM.

## Ejemplos

- **EyeRock29, dinámico y normal.** Con ASM, volteo horizontal, hitboxes y paleta binaria, se generan los recursos de poses y gráficos, las hitboxes y `EyeRock29Palette.bin`. Si se eligieron propiedades de Hitman, se añade `EyeRock29.hitman.json`.
- **Barrel, estático y extended.** Si solo marcas SP3, se genera `BarrelSP3.bin`.
- **Platform, estático integrado y cluster.** Al marcar código e hitboxes, los recursos incluyen `Platform.drawinfo` y `Platform.hitboxinfo`. El menú guarda Cluster como tipo seleccionado.

Para verificarlo, probar la validación del nombre, la disponibilidad de cada opción, Standalone deshabilitado y los archivos generados para proyectos estáticos y dinámicos. La validación de las rutinas en ROM queda para la etapa de ASM.
