# Detener y cancelar el Sprite Ripper

Si se detiene la pose 3 de 5, Dyxen debe conservar las poses 1 y 2 como resultados provisionales, mantener seleccionada la 3 y permitir repetirla con otros parámetros. Si se cancela la sesión, se descartan las cinco poses del lote, incluidas las provisionales. Las poses que ya estaban en el proyecto se conservan.

## Por qué ocurre

En `controls/GraphicsControls/FrameOptimizerDialog.cs`, el botón Stop cancela un token y detiene el temporizador. El cálculo ya iniciado nunca consulta ese token y escribe directamente en la lista que comparte con `SpriteSheetDialog`. Cerrar el diálogo limpia la lista, pero la tarea puede volver a llenarla después. Además, Continue reutiliza el token cancelado y el temporizador interpreta cualquier tarea terminada como éxito, incluso si quedó cancelada o falló.

## Cambio propuesto

**1. Esperar la pose antes de aceptarla.** Sustituir el seguimiento mediante `tick` por un único bucle asíncrono en el diálogo. Cada pulsación de Run o Continue crea su propio `CancellationTokenSource`. Este es el tramo central de cada intento.

Antes, entre `runClick` y `addFrame`:

```csharp
t = Task.Run(() => addFrame(bitmaps[currentBP]), token);
timer1.Start();
// Dentro de addFrame
newFrames.Add(ImageProcessor.FromSpriteSheetToFrames(b, mx, my, pal,
    baseName + currentBP, DynamicSpriteSizeDialog.DynSize, ColorPalette.SelectedPalette));
```

Después, dentro del bucle propuesto:

```csharp
var bitmap = bitmaps[currentBP];
var name = baseName + currentBP;
var size = DynamicSpriteSizeDialog.DynSize;
var paletteId = ColorPalette.SelectedPalette;
var frame = await Task.Run(() => ImageProcessor.FromSpriteSheetToFrames(
    bitmap, mx, my, pal, name, size, paletteId, token), token);
token.ThrowIfCancellationRequested();
pendingFrames.Add(frame);
```

La tarea devuelve una pose. El diálogo la acepta en el hilo de interfaz y solo entonces avanza el contador. Stop señala el token. Al recibir la cancelación, el diálogo mantiene el índice, habilita los controles y permite reintentar. Esperar la salida del cálculo antes de habilitar Continue evita dos optimizaciones simultáneas con parámetros globales. Ante otro error, mostrarlo y mantener la pose disponible para reintentar.

**2. Detener el trabajo dentro del optimizador.** Pasar el token desde `backend/Graphics/ImageProcessor.cs` hasta el proyecto hermano `TileOptimizer`. El siguiente fragmento muestra el cambio en la búsqueda de `TileOptimizer/TileOptimizer.cs`.

Antes:

```csharp
while (heap.Count > 0)
{
    nMin = heap.DeleteMin();
```

Después:

```csharp
while (heap.Count > 0)
{
    token.ThrowIfCancellationRequested();
    nMin = heap.DeleteMin();
```

Comprobarlo también durante la preparación de candidatos, la expansión de nodos y los recorridos largos de reducción y construcción gráfica. Conservar las firmas existentes mediante sobrecargas que deleguen con `CancellationToken.None`.

**3. Entregar el lote completo una sola vez.** Usar una lista provisional propia de cada instancia de `FrameOptimizerDialog`. En el constructor y al completar la última pose, el cambio es:

```csharp
// Antes, en el constructor
newFrames = nF;
// Al terminar, la lista compartida ya recibió las poses.
DialogResult = DialogResult.OK;
```

```csharp
// Después, como campos de instancia
private readonly List<Frame> pendingFrames = new List<Frame>();
private readonly List<Frame> destination;
// En el constructor
destination = nF;
// Tras aceptar la última pose, en el hilo de interfaz
destination.AddRange(pendingFrames);
DialogResult = DialogResult.OK;
```

Cancelar y cerrar con la X deben usar la misma salida. Si hay trabajo activo, aplazar el cierre, marcar la sesión como cancelada, señalar el token y esperar sin bloquear la interfaz. Al terminar la tarea, descartar la lista y cerrar con `DialogResult.Cancel`. Si el usuario ya había pulsado Stop, Cancelar debe seguir teniendo prioridad sobre el reintento. Liberar el token al terminar cada intento. El formulario principal ya incorpora las poses únicamente cuando recibe OK.

## Cómo comprobarlo

- Detener durante la pose 3, cambiar un parámetro y continuar. Deben generarse las cinco poses en orden y la tercera debe aparecer una sola vez.
- Cancelar durante la primera o la última pose, también con la X. Abrir otro lote enseguida y comprobar que el proyecto solo recibe las poses del lote aceptado.
- Detener y reintentar dos veces la misma pose. Verificar que el cálculo se detiene, que el contador conserva su posición y que el lote puede completarse.
