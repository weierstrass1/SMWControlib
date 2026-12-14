# Dyxen · Reutilización de tiles antes del rippeo

**Objetivo.** Detectar gráficos repetidos en todo el sprite sheet, incluso desplazados o volteados. Cada aparición conserva su posición y su flip. Dentro de una pose, las apariciones comparten espacio en VRAM. Entre poses, los gráficos quedan en la misma orientación para que el separador pueda reconocerlos.

## 1. Indexar el sprite sheet una vez

Al iniciar el rippeo, convertir cada pose a índices de paleta SNES con la misma conversión que usa `ImageProcessor`. El índice 0 representa transparencia. Comparar los índices finales evita distinguir colores que se cuantizan al mismo valor.

Recorrer ventanas interiores de 8×8 y 16×16 con paso de un píxel. Calcular una imagen integral por pose, con una fila y columna de ceros al comienzo. Cada celda contiene la suma de píxeles opacos del rectángulo anterior a esa coordenada.

```csharp
int opaque = sum[x + size, y + size] - sum[x, y + size]
           - sum[x + size, y] + sum[x, y];

if (opaque * 5 < size * size) continue;
```

El umbral del 20 % admite desde 13 píxeles en 8×8 y 52 en 16×16. Solo afecta al índice de repeticiones. El ripper cubre también los detalles finos y los bordes.

| EyeRock, 199 poses de 208×208 | Ventanas interiores | Pasan el filtro |
|---|---:|---:|
| 8×8 | 8.039.799 | 784.066 |
| 16×16 | 7.412.551 | 886.224 |
| Total | 15.452.350 | 1.670.290 |

El filtro elimina un 89,19 % de las ventanas. Los 1.670.290 candidatos incluyen gráficos únicos. Falta medir las repeticiones reales y el tiempo de indexación.

## 2. Reconocer el mismo gráfico bajo cuatro orientaciones

Para cada ventana calcular un hash de 64 bits por orientación, leyendo directamente los índices. Elegir el mínimo y guardar qué transformación lo produjo. En un empate, comparar los píxeles en orden de lectura y después preferir normal, H, V, HV. Así la orientación es determinista incluso para dibujos simétricos.

```csharp
// Pseudocódigo. La clave acota la búsqueda. La igualdad se verifica por píxel.
var (hash, flip) = CanonicalWindow(frame, x, y, size);
var key = (size, hash);
var pattern = index.FindExactOrAdd(key, frameId, x, y, flip);
pattern.Register(frameId);
```

Cada patrón guarda una posición de referencia, su orientación, el número de apariciones y el número de poses distintas. Si coinciden los hashes y difieren los píxeles, conservar ambos patrones bajo la misma clave. Para verificar contra la referencia, conservar las poses indexadas en memoria. EyeRock ocupa unos 8,2 MiB a un byte por píxel.

**CPU y memoria.** Procesar las poses en orden para contar poses distintas con `lastFrameId`. Guardar las referencias en estructuras compactas y evitar una lista por ventana. En la segunda pasada se consulta únicamente la posición que interesa al optimizador. Se puede descartar el índice de patrones con una sola aparición al terminar la primera pasada. Medir el pico de memoria antes de paralelizar.

## 3. Elegir cortes que aprovechen las repeticiones

Mantener el A* de 16×16 y su reducción a 8×8. Usar el índice global antes de buscar, pero evitar fijar todos los tiles frecuentes de entrada. Un área plana puede generar miles de ventanas solapadas que representan prácticamente los mismos píxeles.

**Antes**, en [ImageProcessor.cs](backend/Graphics/ImageProcessor.cs#L29), la cobertura se envía directamente a `BuildFrame`.

```csharp
var tiles = TileOptimizer.TileOptimizer.OptimizeWithin(
    b, 8, 16, searchTime, maxBlocks, token, out int smallCount, out status, heuristicWeight);
```

**Después**, el diálogo construye el índice una vez, antes del bucle de poses. El siguiente pseudocódigo describe el cambio por pose.

```csharp
var deadline = StartDeadline(searchTime);
var baseline = OptimizeWithin(frame, deadline.Remaining, token);
var best = PackUnique(baseline);

foreach (var tile in baseline)
{
    token.ThrowIfCancellationRequested();
    if (deadline.Expired) break;
    foreach (var replacement in RepeatedCuts(tile, best, index))
    {
        if (deadline.Expired) break;
        if (PreservesCoverage(best, tile, replacement) &&
            ImprovesCost(best, tile, replacement))
            best.Replace(tile, replacement);
    }
}
return BuildFrame(best);
```

**Cómo buscar un reemplazo.** Mantener un contador de cobertura por píxel. Para un tile de lado `s`, tomar los píxeles opacos que solo él cubre. Si sus extremos horizontales son `xmin` y `xmax`, los orígenes posibles van de `xmax - s + 1` a `xmin`, inclusive. Aplicar la misma regla en Y y recortar a los límites de la pose. Si no hay píxeles exclusivos, probar eliminar el tile. Al aceptar un cambio, actualizar los contadores y las referencias a los gráficos.

Así se prueban como máximo 256 posiciones por tile de 16×16 y 64 por tile de 8×8. Una ventana ajustada por los cuatro lados tiene una sola posición. Leer siempre los colores de la pose original, incluso en zonas ya cubiertas.

**Ejemplo.** Un tile de 16×16 cubre en exclusiva las columnas 10 a 22. Puede empezar entre 7 y 10. Si en X=8 coincide con la cabeza de otras poses y en X=10 incluye parte del brazo, preferir X=8 siempre que conserve la cobertura y el coste local.

## 4. Medir el ahorro y escribir la pose

Descartar resultados que excedan la zona dinámica o el límite de dibujo. Comparar en este orden, prefiriendo el valor menor salvo en el último criterio.

1. Bloques necesarios para empaquetar la pose, `únicos16 + techo(únicos8 / 4)`.
2. Bytes de gráficos útiles, `128 × únicos16 + 32 × únicos8`. Registrar aparte los bytes finales con relleno.
3. Entradas de dibujo de la pose.
4. En empate, preferir patrones presentes en más poses distintas. Contar cada gráfico único una vez y ponderar por sus bytes. La frecuencia estima oportunidades de reutilización. El ahorro entre poses se comprueba al exportar.

En [FillGFX](backend/Graphics/ImageProcessor.cs#L240), hoy se avanza un espacio por aparición. La propuesta asigna un espacio por gráfico único dentro de cada pose.

```csharp
// Antes, para cada aparición de 16×16.
f.AddTile(new TileMask(TileSP.SP23,
    Tile.CreateFromGraphics(gfx, x / 8, y / 8, 16), 2, false, false)
    { XDisp = tile.X * 2, YDisp = tile.Y * 2 });
i += 2;

// Después, para ambos tamaños. El diccionario se reinicia en cada pose.
if (!slots.TryGetValue(pattern.Id, out var graphic))
{
    graphic = WriteCanonicalTile(gfx, pattern);
    slots.Add(pattern.Id, graphic);
}
f.AddTile(new TileMask(TileSP.SP23, graphic, 2, flip.X, flip.Y)
    { XDisp = tile.X * 2, YDisp = tile.Y * 2 });
```

Dos botas de 16×16 en espejo pasan de 256 a 128 bytes con dos entradas de dibujo. Si una bota reaparece en otra pose, esa pose también recibe el gráfico canónico en su propia zona dinámica. [ResolveGraphics](backend/Logic/SpriteResourceExport.Sections.cs#L24) podrá reconocer los mismos bytes al exportar.

## 5. Límites y validación

- El ajuste local conserva la cobertura inicial como respaldo. Puede perder oportunidades que exijan mover varios tiles juntos o cambiar sus tamaños. Tampoco rescata una pose que el optimizador rechace por capacidad antes de deduplicar. No garantiza el óptimo global.
- Mostrar el progreso del análisis inicial por separado. El tiempo máximo por pose incluye búsqueda y ajuste. Si se agota, usar la mejor cobertura completa disponible. Detener cancela la operación actual y cancelar descarta el lote. Reutilizar el índice al reintentar si siguen iguales el sheet, la división en poses y la paleta.
- Comparar EyeRock y Klobber en tres modos experimentales con el mismo tiempo y heurística. Medir el ripper actual, la deduplicación de la cobertura actual y el ajuste de cortes con índice previo. Registrar tiempo, RAM máxima, entradas OAM, bloques por pose y bytes del binario con y sin separación.
- Reconstruir cada pose y comparar todos los índices y transparencias. Incluir espejos H, V y HV, una figura simétrica, poses vacías y dos patrones distintos con hash forzado a coincidir.

**Criterio para conservar el análisis previo.** Debe ahorrar gráficos adicionales frente a deduplicar solo al final. Si el beneficio se concentra en pocos sprites, conviene que el análisis previo sea opcional.
