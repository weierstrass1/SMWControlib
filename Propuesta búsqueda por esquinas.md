# Elegir la próxima colocación por las esquinas que quedan

**Propuesta.** En cada paso, buscar un píxel pendiente donde dos bordes adyacentes permitan reducir todas las posiciones de un tile del mismo tamaño a una sola. Si queda una única alternativa entre los tamaños permitidos, colocarla directamente y buscar la siguiente esquina. Si quedan varias, ramificar desde esa esquina. El objetivo sigue siendo minimizar la cantidad de tiles y, a igualdad de cantidad, el área total, respetando el cupo de 8×8.

## Cuándo una esquina fija la posición

Tomemos un píxel pendiente P y un tile de lado S. Todas las posiciones que pueden tapar P están dentro de una ventana de **(2S−1) × (2S−1)** alrededor de P. Para 8×8 son 15×15; para 16×16 son 31×31. La ventana abarca la unión de los tiles posibles. El tile que finalmente se coloca sigue midiendo S×S.

Por ejemplo, para una **esquina superior izquierda**, comprobar en esa ventana que todos los píxeles pendientes están en la fila de P o debajo **y** en la columna de P o a su derecha. En ese caso, colocar el tile con su esquina superior izquierda en P. Las otras tres orientaciones se obtienen por simetría. En el borde del lienzo, usar una colocación legal que conserve esa cobertura, desplazándola hacia dentro si el formato exige que quepa completa.

**Por qué conserva el óptimo.** Cualquier tile S×S que cubra P alcanza como máximo S−1 píxeles a su derecha y debajo. El tile anclado en P cubre todos los pendientes que esa alternativa podía alcanzar. En cualquier solución podemos intercambiar ambos tiles sin aumentar su cantidad, área ni consumo del cupo de pequeños. El solapamiento con tiles previos está permitido.

Dos vecinos vacíos sirven para **encontrar candidatos** rápidamente. Para autorizar el descarte hay que mirar la ventana completa. Por ejemplo, con P en (8,8), sus vecinos superior e izquierdo pueden estar vacíos y aun así quedar un píxel pendiente en (6,7). Un 8×8 desplazado puede cubrir ambos. Anclarlo en (8,8) perdería esa posibilidad. Esta distinción permite usar esquinas irregulares para orientar la búsqueda sin comprometer su exactitud.

## Cambio en el código

**Antes.** En `OptimizerProcessor.GetBestOption` se prueban ambos tamaños para cada píxel pendiente y se retorna temprano cuando el número estimado de opciones llega a dos:

```csharp
currOpts1 = GetOptions(m, i, j, smallSize);
currOpts2 = GetOptions(m, i, j, bigSize);
currOpts = Math.Max(0, currOpts1.TotalOptions) + Math.Max(0, currOpts2.TotalOptions);
```

El código ya examina una ventana por tamaño y `Node.Expand` ya reconstruye la máscara pendiente. El cambio propuesto aprovecha esa máscara para encontrar primero una colocación demostrablemente intercambiable y para considerar el cupo de pequeños **antes** de elegir el píxel.

**Después.** Esquema de la selección, compartido por la raíz en `TileOptimizer.Optimize` y por `Node.Expand`:

```csharp
var sizes = remainingSmallTiles > 0 ? bothSizes : largeOnly;
foreach (var pixel in FindCornerCandidates(remainingMask))
{
    var moves = new List<Tile>();
    foreach (var size in sizes)
    {
        if (TryAnchorCorner(remainingMask, pixel, size, out var tile))
            moves.Add(tile);
        else
            moves.AddRange(LegalPlacementsCovering(pixel, size));
    }
    if (moves.Count == 1)
        return moves;
    KeepPixelWithFewestMoves(pixel, moves);
}
```

Si se encuentran varias orientaciones válidas para un mismo tamaño, basta una. Si un tamaño queda anclado y el otro admite alternativas, conservar las de ambos. Si falta una esquina demostrable, elegir otro píxel pendiente y conservar todas sus colocaciones legales, salvo descartes justificados por cobertura equivalente o superior al mismo coste. Para la garantía global hay que verificar también esa ruta de respaldo.

**Ejemplo.** En un rectángulo opaco de 32×16 con el cupo de pequeños agotado, la esquina superior izquierda fija el primer 16×16. Tras cubrirlo, la columna 16 pasa a ser el borde izquierdo de lo pendiente. La nueva esquina fija el segundo tile. La cobertura usa dos tiles, el mínimo posible por área. Con cupo disponible, una esquina puede fijar **la posición de cada tamaño** y aun así dejar dos ramas.

## Cómo probarlo

Comprobé la regla de intercambio en un modelo reducido de tiles 2×2. Enumeré las 512 máscaras de una ventana 3×3 y las cuatro orientaciones. En las 128 comparaciones de colocaciones que cumplían la condición, el anclaje conservó toda la cobertura pendiente de la alternativa.

Para validar la implementación, comparar contra enumeración exhaustiva en máscaras pequeñas, incluyendo esquinas cóncavas, píxeles aislados, bordes del lienzo y cupos de pequeños agotados. Después usar las **199 poses de SM64EyeRock** bajo las mismas condiciones para ambas búsquedas. Registrar por pose tiempo, nodos expandidos, colocaciones forzadas y coste certificado. Repetir con máximo de cuatro pequeños y sin ese límite. La medición decisiva es cuánto tardan las poses difíciles en alcanzar un óptimo demostrado. Esta propuesta aún no tiene una medición de velocidad sobre el sheet.
