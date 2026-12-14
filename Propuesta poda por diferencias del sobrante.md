# Poda por diferencias del sobrante

## Resultado de la implementación

La primera etapa de `CornerSearch` compara sobrantes tras dos colocaciones de 16×16. La cota amplía el mayor grupo común que puede reutilizar de los conjuntos de píxeles separados que ya preparaba el buscador. Los 512 casos de una máscara de 3×3 con tiles de 2×2 coincidieron con una enumeración independiente en cobertura y número mínimo de tiles.

| Pose y presupuesto | Generados | Tras inclusión | Cortes adicionales por diferencia |
|---|---:|---:|---:|
| 28, 18 tiles | 211 | 121 | 29 |
| 29, 20 a 22 tiles | 192 | 72 | 0 |

En el ensayo Release con 400 ms por intento, la variante nueva conservó la cobertura de 18 para la pose 28 y de 22 para la pose 29. Ambas variantes descartaron 20 y agotaron el tiempo con 21. En una pasada sin instrumentación, con 22 la anterior tardó 86 ms y la nueva 81 ms. La pasada instrumentada invirtió esa diferencia. La reducción de la frontera está demostrada en esta muestra y la mejora de tiempo en la pose 29 sigue sin demostrarse.

Comparar ramas que gastaron los mismos tiles después de dos colocaciones. La idea es aprovechar la zona pequeña donde difieren y podar cuando esa diferencia demuestra que una rama necesita más tiles de los disponibles. Empezaría por la búsqueda con tiles de 16×16, donde se atasca EyeRock.

## Antes y después

Hoy, `CornerSearch.Find` genera los movimientos de un nodo y explora cada uno en profundidad.

```csharp
foreach (Tile tile in best)
{
    // Aplica el tile, explora su rama y restaura el estado.
    bool solved = Find(slots - 1, nextSmallLeft, nextLargeLeft, trackRows);
    if (solved) return true;
}
```

En la versión propuesta, generar una frontera corta de dos colocaciones. Para cada grupo de ramas con el mismo gasto, separar la parte común de los píxeles exclusivos de cada sobrante.

```csharp
foreach (var state in RemoveDominated(frontier))
{
    var difference = state.Pending.Except(commonPending);
    int commonBound = CountSeparatedWitnesses(commonWitnesses, state.Pending);
    int extraBound = ExtendWitnesses(commonWitnesses, difference);
    if (commonBound + extraBound > state.TilesLeft)
        continue;

    Explore(state);
}
```

En el esquema, `commonWitnesses` se elige una vez por grupo y contiene únicamente píxeles pendientes en **todas** sus ramas. Por eso `commonBound` es simplemente el tamaño del conjunto. `ExtendWitnesses` recorre los píxeles exclusivos y añade uno solo si está a 16 píxeles o más en X o en Y de **cada** punto ya elegido. Así ningún 16×16 puede cubrir dos puntos del conjunto combinado. En la implementación, reutilizar la lista común y limitar la comparación a las columnas que difieren. Conservar las cotas independientes que ya usa el algoritmo y tomar la mayor.

## Qué se puede descartar

- **Sobrante incluido.** Si A deja un subconjunto de lo que deja B y tienen el mismo gasto, descartar B. Si ambas zonas se cubrían con un solo tile, sigue siendo válido eliminar la alternativa redundante.
- **Presupuesto imposible.** Si la parte común tiene cuatro puntos separados y quedan cinco tiles, una rama que permite añadir dos puntos exclusivos al mismo conjunto exige al menos seis. Se descarta aunque su sobrante sea incomparable con el de otra rama. Una rama que solo permite añadir un punto sigue siendo candidata.
- **Cobertura compartida.** Si un punto de la diferencia queda a menos de 16 en ambos ejes de un punto común, puede compartir tile con él. No se le suma un tile por separado. Ocho píxeles juntos pueden añadir un solo punto al conjunto, igual que dos juntos. La cota puede subestimar la dificultad y aun así conserva el óptimo.

## Cómo probarlo

1. Comparar en máscaras pequeñas contra enumeración exhaustiva. Incluir dos diferencias compactas con el mismo coste, una diferencia cuyos píxeles comparten tile con el cuerpo y otra que obliga a superar el presupuesto.
2. En la pose 29 de EyeRock, usar intentos de 400 ms con presupuesto de 21. Comparar la búsqueda actual, la frontera con inclusión y la frontera con inclusión más la cota por diferencias. Medir cuántas ramas corta cada regla, cuánto cuesta calcularla y si alcanza a decidir la factibilidad.
3. Repetir con el presupuesto factible de 22 y con una pose que se resuelva rápido. La frontera de dos colocaciones es una decisión de rendimiento. Las reglas de poda dependen de los píxeles pendientes y del presupuesto, y se aplican a cualquier silueta.
