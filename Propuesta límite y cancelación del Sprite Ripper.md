# Límite por pose y cancelación del Sprite Ripper

## Implementación y verificación

El desplegable ofrece **5, 10, 20, 30 y 45 segundos, y 1, 5 y 10 minutos**. El valor inicial es **1 minuto**. Con la pose 29 de EyeRock y cupo de cuatro pequeños, el plazo de 5 s devolvió **22 tiles, uno de 8×8**, con el mínimo total demostrado y el desempate abierto. Un plazo de prueba inmediato devolvió una cobertura inicial válida de 26 tiles y se pudo convertir en frame. Con cupo de un pequeño y plazo suficiente, el resultado de 22 tiles se certificó como óptimo.

En pruebas automatizadas del diálogo se completaron Stop y reintento, Cancelar durante la búsqueda y cierre con X. En los tres casos, el lote cancelado dejó intacta la lista de destino. También se comprobó que el desplegable tuviera ocho opciones con un minuto seleccionado y desapareciera Extra Children.

## 1. Usar la mejor cobertura al vencer el tiempo

Agregar al formulario **Tiempo máximo por pose**, ajustable antes de ejecutar o reintentar. Es un límite cooperativo de búsqueda. Construir el frame con el resultado puede añadir tiempo de importación.

**Antes**, `TileOptimizer` espera a que termine la búsqueda exacta:

```csharp
return result ?? new CornerSearch(bmp, smallSize, bigSize, smallLimit, token)
    .Solve(out tiles8x8);
```

**Después**, ambas búsquedas comparten el plazo y la mejor cobertura completa. Esquema del nuevo flujo:

```csharp
var best = new BestCover(BuildInitialCover(bitmap));
var progress = new SearchProgress(maxPoseTime, userToken, best);

if (TrySolveExactly(bitmap, progress))
    return best.ToResult(SearchStatus.Optimal);

userToken.ThrowIfCancellationRequested();
return best.ToResult(progress.MinimumTileCountProven
    ? SearchStatus.MinimumCountProven
    : SearchStatus.BestFound);
```

Generar primero una cobertura válida con tiles grandes. Guardar cada mejora en cuanto se encuentra, aunque la búsqueda se interrumpa más adelante o cambie de estrategia. Comparar primero cantidad de tiles y después área, respetando el cupo de 8×8 y la capacidad gráfica de la pose. Si la cobertura inicial no cabe en esa capacidad, seguir buscando una que sí quepa hasta el plazo. Si no se consigue, dejar la pose pendiente con un aviso y permitir ajustar los parámetros y reintentar. Los puntos de control revisan primero la cancelación del usuario y luego el plazo.

**Ejemplo.** En EyeRock, si se demuestra que hacen falta 22 tiles y se encuentra una cobertura con un 8×8 antes de que venza el plazo, publicar esa cobertura. El resumen indicará que el total es mínimo y que el desempate por área quedó pendiente. Si vence antes de demostrar el mínimo, indicar que se usó la mejor cobertura encontrada. Después de aceptar la pose, continuar con la siguiente.

## 2. Quitar Extra Children

**Antes**, `FrameOptimizerDialog` restaura el selector y el evento lee su valor:

```csharp
maxExtraChildrens.SelectedIndex = _maxExtChildrensDef;
// En maxExtraChildrensSelectedIndexChanged
CropNode.MaxAddedPerCycle = _maxExtChildrens;
```

**Después**, fijar el valor para cada intento:

```csharp
CropNode.MaxAddedPerCycle = 0;
```

Quitar el selector y su etiqueta del diseñador y eliminar su evento, valores y estado guardado en el formulario. El optimizador activo ya prescinde de ese ajuste.

## 3. Corregir Stop, Cancelar y la X

**Antes**, Stop y el cierre solicitan cancelación directamente, mientras la tarea y la limpieza del diálogo dependen del campo `activeRun`:

```csharp
activeRun.Cancel();
// Al salir de runClick
activeRun.Dispose();
activeRun = null;
```

**Después**, cada intento conserva su propia fuente de cancelación. Un único método de la interfaz registra la acción y solicita la cancelación una sola vez. Cancelar o cerrar con la X tiene prioridad si llega después de Stop.

```csharp
using (var run = new CancellationTokenSource())
{
    activeRun = run;
    try
    {
        var result = await ExtractPoseAsync(run.Token, maxPoseTime);
        run.Token.ThrowIfCancellationRequested();
        pendingFrames.Add(result.Frame);
    }
    catch (OperationCanceledException) when (run.IsCancellationRequested)
    {
        // La pose en curso queda pendiente.
    }
    finally
    {
        activeRun = null;
    }
}
FinishAttempt();
```

`FinishAttempt` actúa en el hilo de interfaz tras finalizar la tarea y liberar la fuente. Con **Stop**, mantiene el índice y las poses provisionales anteriores, habilita los controles y permite reintentar. Con **Cancelar** o **X**, descarta todo el lote y cierra. El cierre se aplaza mientras exista una tarea activa. Si Stop o Cancelar coinciden con el plazo, prevalece la acción del usuario. Los errores inesperados conservan su mensaje y su rastro para diagnóstico. La causa de la excepción reportada queda por reproducir durante la implementación.

## Pruebas

- En EyeRock, forzar el vencimiento antes y después de demostrar el mínimo total. Verificar cobertura, cupos y estado de optimalidad, y comprobar que el lote avance.
- Pulsar Stop durante la búsqueda, durante la conversión a frame y cuando vence el plazo. Reintentar la misma pose y comprobar que aparece una sola vez.
- Pulsar Cancelar o la X durante la primera o la última pose, y después de Stop. Verificar que el lote se descarte sin mostrar una excepción de cancelación ni modificar las poses existentes.
- Completar un lote con plazo suficiente y comparar cantidad y área contra la búsqueda exacta. Confirmar que Extra Children desaparece y que su valor se fija en cero.
