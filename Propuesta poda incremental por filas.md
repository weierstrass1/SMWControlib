# Poda incremental por filas para EyeRock

## Resultado

Implementada en `CornerSearch` para la búsqueda inicial con tiles grandes y profundidades 4 a 7. Dyxen compiló en Release.

| Pose | Presupuesto | Antes | Incremental |
|---:|---:|---|---|
| 28 | 18 | Factible en 18 ms | Factible en 8 ms |
| 29 | 20 | Imposible en 8 ms | Imposible en 8 ms |
| 29 | 21 | Agotó 400 ms | Agotó 400 ms |
| 29 | 22 | Factible en 86 ms | Factible en 91 ms |

Estos tiempos son de una pasada por presupuesto. En otra copia, la verificación recalculó las filas desde cero y coincidió con los valores incrementales en 16.879 estados del intento con 21 tiles. En ese intento instrumentado la cota cortó 5.453 estados. Sigue pendiente decidir si 21 tiles alcanzan.

La propuesta aplica a la búsqueda del mínimo de tiles con 16×16. En la pose 29, la cota por filas habría descartado más de la mitad de los estados que sobrevivían a las podas actuales en profundidades 5 y 6. Recalcularla recorriendo toda la máscara seguía agotando los 400 ms. La idea es mantener los mínimos de cada fila a medida que cambia la cobertura.

## Antes

En `CornerSearch.Find`, tras las cotas existentes y la consulta a la caché, se generan las colocaciones de la primera fila pendiente:

```csharp
if (failed.Contains(key)) return false;
var best = Moves(top, left, smallLeft, largeLeft);
```

`surface[x]` indica el primer píxel pendiente de la columna. Los mínimos por fila calculados al inicio describen la silueta original.

## Después

Inicializar `pendingRowBounds` con los mínimos de la máscara original. Para recalcular una fila, recorrer de izquierda a derecha sus píxeles opacos pendientes. Al encontrar el primero, contar un tramo y saltar 16 posiciones. Un píxel original en `(x, y)` sigue pendiente si `y >= surface[x]`.

```csharp
if (failed.Contains(key)) return false;
if (smallLeft == 0 && path.Count >= 4 && path.Count <= 7 &&
    PackingBound(pendingRowBounds, large) > slots)
    return false;

var best = Moves(top, left, smallLeft, largeLeft);
```

En el bucle que prueba cada tile, actualizar el estado de las filas junto con `surface`:

```csharp
// Después de actualizar surface y antes de entrar al hijo
SaveAndRefreshRows(top, endY, savedRowBounds);
bool solved = Find(slots - 1, nextSmallLeft, nextLargeLeft);

// Al deshacer el tile, junto con la restauración de surface
Array.Copy(savedRowBounds, 0, pendingRowBounds, top, endY - top);
```

`SaveAndRefreshRows` guarda el valor anterior y recalcula solo las filas de `top` a `endY - 1`. Un tile alineado a la primera fila pendiente solo quita píxeles dentro de esa franja. La actualización empieza desde la raíz para que los valores ya sean correctos al llegar a profundidad 4. Por encima de profundidad 7 se puede omitir también el mantenimiento, porque ningún descendiente usará la cota en este ensayo.

`PackingBound` elige las filas separadas por al menos 16 que sumen más tramos. Por ejemplo, si en filas 12, 28 y 44 hacen falta 3, 3 y 2 tramos, se requieren al menos 8 tiles distintos. Con 7 disponibles se cierra la rama. Con 8 disponibles se sigue explorando.

## Prueba

- Aislar la pose 29 con presupuesto de 21 tiles de 16×16. Comparar la versión actual, la cota que recorre toda la máscara y la incremental. Usar la misma versión Release y cancelación a los 400 ms por intento. Medir cortes, expansiones y tiempo gastado en la cota.
- Comparar los conteos de ambas cotas sobre los mismos estados antes de medir velocidad. Una prueba con límite de nodos permite comparar el mismo tramo de búsqueda. Registrar aparte si alguna variante logra decidir la factibilidad de los 21 tiles.
- Comprobar que la pose 28 conserve sus 18 tiles y que la pose 29 siga siendo factible con 22. Verificar la restauración de filas al retroceder y contrastar el coste óptimo con enumeración exhaustiva en máscaras pequeñas. El rango 4–7 es el punto de partida que sugieren los conteos de EyeRock.
