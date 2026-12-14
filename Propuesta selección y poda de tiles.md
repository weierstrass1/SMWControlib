# Selección del píxel y poda en TileOptimizer

## Resultado de la implementación

La búsqueda calcula los candidatos útiles de cada tamaño una vez por estado mediante una tabla de sumas de la máscara pendiente. Cuenta cuántos llegan a cada píxel y da prioridad al de menor número de opciones. Usa una cobertura inicial, cotas por píxeles separados y área, y una tabla de estados repetidos.

La selección global se intenta durante ocho expansiones. Si agota ese presupuesto, la búsqueda por esquinas resuelve la pose desde el inicio. Ambas rutas entregan una cobertura cuando demuestran el mínimo de tiles y el desempate por área. La versión global coincidió con un verificador independiente en las 512 máscaras de 3×3 con cinco cupos de tiles pequeños, para un total de 2.560 casos.

EyeRock se probó con cuatro tiles pequeños como máximo y 500 ms de cancelación por intento. La numeración corresponde al diálogo de Dyxen. La pose 29 es el índice 28 del PNG.

| Pose | Esquinas | Implementación combinada | Tiles totales y pequeños |
|---:|---:|---:|---:|
| 1 | 25 ms | 13 ms | 2 y 0 |
| 27 | 27 ms | 38 ms | 18 y 0 |
| 28 | 17 ms | 44 ms | 18 y 0 |
| 29 | Agotó el tiempo | Agotó el tiempo | Pendiente |

Son tiempos de una pasada. La búsqueda global por sí sola agotó los 500 ms en las poses 27, 28 y 29. El presupuesto limita ese coste, aunque la muestra aún muestra una regresión en las poses 27 y 28.

Después de colocar cada tile, elegir el siguiente píxel entre todos los pendientes. Si alguno tiene una única colocación útil, aplicarla directamente. Si todos admiten varias, elegir el que tenga menos. La búsqueda sigue minimizando primero la cantidad de tiles y luego el área total, con el cupo configurado de 8×8.

## Antes

En `CornerSearch.Find`, la búsqueda actual compara los extremos de la primera fila pendiente.

```csharp
var best = Moves(top, left, smallLeft, largeLeft);
if (right != left && best.Count > (smallLeft > 0 && largeLeft > 0 ? 2 : 1))
{
    var other = Moves(top, right, smallLeft, largeLeft);
    if (other.Count < best.Count) best = other;
}
```

La primera fila permite alinear el tile por arriba y guardar solo el primer píxel pendiente de cada columna. Si elegimos un píxel interior, pueden quedar píxeles pendientes por encima y por debajo del tile en esa columna. Para representar ambos, usar una máscara de bits con todos los píxeles pendientes.

## Después

Preparar una vez las colocaciones legales de 8×8 y 16×16 que tocan píxeles opacos. Guardar qué píxeles cubre cada colocación y qué colocaciones cubren cada píxel. Al expandir, intersectar esas coberturas con la máscara pendiente.

```csharp
foreach (int pixel in PendingPixelsWithEdgesFirst(pending))
{
    var moves = UsefulPlacements(pixel, pending, smallLeft, largeLeft);
    if (moves.Count == 1)
        return moves;
    if (best == null || moves.Count < best.Count)
        best = moves;
}
return best;
```

Las esquinas y los bordes sirven para ordenar el recorrido. Una colocación es forzada cuando queda una sola después de aplicar los cupos y eliminar coberturas dominadas. Si un píxel admite dos posiciones de 16×16 y una cubre todo lo que alcanza la otra, queda una opción grande. Si también admite un 8×8, quedan dos opciones y se exploran ambas. Al colocar un tile, actualizar la máscara y volver a evaluar. Una franja recién cubierta puede dejar una esquina que antes no existía.

Para evitar revisar combinaciones de más, empezar por los píxeles con menos candidatos según el índice. Interrumpir la comprobación de un píxel si ya encontramos tantas coberturas útiles como la mejor alternativa **y** podemos demostrar que las posiciones aún sin revisar no eliminarán ninguna de las contadas. En la primera versión es más sencillo calcular todas las coberturas de cada píxel y medir ese coste por separado.

## Poda

```csharp
if (A.Cost == B.Cost && A.PendingCoverage.IsSubsetOf(B.PendingCoverage))
    Discard(A);

if (tileLowerBound > incumbent.TileCount ||
    (tileLowerBound == incumbent.TileCount && areaLowerBound >= incumbent.Area))
    return;
```

- **Por cobertura.** Comparar colocaciones del mismo tamaño dentro del estado actual. Reemplazar una por otra que cubra un superconjunto conserva la cantidad, el área y el cupo. Si cubren exactamente lo mismo, conservar una sola.
- **Por coste.** Encontrar primero una cobertura válida para tener un tope. Sumar los tiles ya colocados y una cota de los necesarios. Usar el máximo entre las cotas por área y por píxeles separados al menos 16 en X o Y. Si el total coincide con la mejor solución, solo cerrar la rama si una cota de área demuestra que tampoco puede mejorar el empate. Por ejemplo, si la mejor usa 13 tiles y una rama necesita al menos 14, cerrarla. Si necesita al menos 13 y podría usar más tiles pequeños, seguir.
- **Por estado repetido.** Guardar los intentos demostrados imposibles para la misma máscara y los mismos presupuestos de tiles grandes y pequeños. Ignorar los estados interrumpidos por cancelación.

Un orden voraz puede servir para obtener pronto el primer tope. La búsqueda devuelve esa cobertura como óptima cuando ha resuelto o podado todas las ramas capaces de mejorarla.

## Verificación con EyeRock

Comparar la búsqueda actual y la nueva en la pose que se queda procesando cuando el diálogo muestra 29, comprobando el índice del fotograma, y en dos poses cercanas que terminen rápido. Aplicar el mismo límite de tiempo y cupo de pequeños. Registrar tiempo, nodos expandidos, colocaciones forzadas, cantidad de tiles y área. Marcar aparte las coberturas provisionales y los tiempos agotados.

Antes de medir EyeRock, contrastar el resultado con enumeración exhaustiva en máscaras pequeñas. Incluir un borde interior, dos colocaciones del mismo tamaño con coberturas incomparables y un empate que solo pueda resolverse por área.
