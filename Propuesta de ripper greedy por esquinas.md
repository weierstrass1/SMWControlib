# Completar el ripper por esquinas

Conservar `GeometryChecker` y `SpritesheetRipper`. El detector mantiene el cálculo de extremos y franjas que ya tienes.

## GeometryChecker

Tres métodos.

1. `FindCorner` parte de tu `Branches`. Corregir la fila inicial, comprobar las cuatro orientaciones con las mismas franjas y devolver la esquina con mayor cobertura si hay varias. Devolver `null` cuando ninguna cumple.
2. `IsFreeSpace` es tu `IsFreeArea`, con el mismo recorrido.
3. `GetCornerTiles` toma la esquina y prueba cubrir sus píxeles con uno, dos y tres tiles de 8×8. Si ninguna combinación cabe en el cupo, devuelve el 16×16. La comprobación vive en ese método.

El arreglo de coordenadas en el detector es pequeño.

```csharp
// Antes
for (int j = yMin, j1 = 0; j < ylimit; j += width, j1++)

// Después
for (int j = yMin, j1 = yMin / width; j < ylimit; j += width, j1++)
```

## SpritesheetRipper

Hoy el `Parallel.For` calcula un mínimo y el método devuelve una lista vacía. Después, el mismo bucle paralelo buscaría una esquina en cada iteración. Solo el hilo que dirige el ripper modifica la máscara.

```csharp
// Firmas propuestas:
// Tile? GeometryChecker.FindCorner(int x, int y, int width, int height,
//     int size, bool[] pending)
// IReadOnlyList<Tile> GeometryChecker.GetCornerTiles(Tile corner, int width,
//     int height, int smallSize, bool[] pending)

var result = new List<Tile>();
while (Array.IndexOf(trimmed, true) is int first && first >= 0)
{
    Tile? corner = null;
    var gate = new object();

    Parallel.For(first, trimmed.Length, (i, loop) =>
    {
        if (!trimmed[i]) return;

        var found = GeometryChecker.FindCorner(i % width, i / width,
            width, height, tileBigSize, trimmed);
        if (found is not Tile candidate) return;

        lock (gate)
            corner ??= candidate;
        loop.Stop();
    });

    // Advance even when the exterior-strip rule finds no corner.
    var region = corner ?? new Tile
    {
        X = first % width,
        Y = first / width,
        Width = tileBigSize,
        Height = tileBigSize
    };

    foreach (var tile in GeometryChecker.GetCornerTiles(region, width, height, tileSmallSize, trimmed))
    {
        for (int y = Math.Max(0, tile.Y); y < Math.Min(height, tile.Y + tile.Height); y++)
        for (int x = Math.Max(0, tile.X); x < Math.Min(width, tile.X + tile.Width); x++)
            trimmed[y * width + x] = false;

        result.Add(new Tile { X = tile.X + xOffset, Y = tile.Y + yOffset,
            Width = tile.Width, Height = tile.Height });
    }
}
return result;
```

`Stop` acepta la primera esquina publicada por un trabajador. Si dos trabajadores encuentran esquinas a la vez, el orden puede variar entre ejecuciones. La comparación de cobertura es entre las esquinas del mismo píxel, como planteaste.

## Ejemplos

- Una esquina de 6×7 cabe en un 8×8 y cuesta 32 bytes. El ripper borra esa zona y vuelve a lanzar la búsqueda.
- Una esquina que contiene una franja de 16×6 requiere dos 8×8 y cuesta 64 bytes.
- Si el mismo píxel admite esquinas que cubren 34 y 48 píxeles, `FindCorner` devuelve la de 48. Luego `GetCornerTiles` decide qué tiles colocar.
- Si ninguna esquina pasa las franjas, el ripper coloca tiles en la región del primer píxel pendiente. Así el loop sigue avanzando.

## Código de selección local

```csharp
public static IReadOnlyList<Tile> GetCornerTiles(Tile corner, int width, int height,
    int smallSize, bool[] pending)
{
    var pixels = new List<(int X, int Y)>();
    for (int y = Math.Max(0, corner.Y); y < Math.Min(height, corner.Y + corner.Height); y++)
    for (int x = Math.Max(0, corner.X); x < Math.Min(width, corner.X + corner.Width); x++)
        if (pending[y * width + x]) pixels.Add((x, y));

    var tiles = new List<Tile>(3);
    for (int limit = 1; limit <= 3; limit++)
        if (Cover(pixels, limit)) return tiles;

    return [corner];

    bool Cover(List<(int X, int Y)> remaining, int slots)
    {
        if (remaining.Count == 0) return true;
        if (slots == 0 || remaining.Count > slots * smallSize * smallSize) return false;

        int minX = remaining.Min(p => p.X), minY = remaining.Min(p => p.Y);
        var first = remaining[0];
        for (int y = Math.Max(minY, first.Y - smallSize + 1); y <= first.Y; y++)
        for (int x = Math.Max(minX, first.X - smallSize + 1); x <= first.X; x++)
        {
            var rest = remaining.FindAll(p => p.X < x || p.X >= x + smallSize ||
                p.Y < y || p.Y >= y + smallSize);
            tiles.Add(new Tile { X = x, Y = y, Width = smallSize, Height = smallSize });
            if (Cover(rest, slots - 1)) return true;
            tiles.RemoveAt(tiles.Count - 1);
        }
        return false;
    }
}
```

El código local asume tamaños 8 y 16, como en los ejemplos. Un cupo finito por pose se pasa al método y limita el `for` a los 8×8 disponibles.
