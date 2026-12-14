# Poda por filas para tiles de 8×8 y 16×16

## Resultado

Se retiró la cota experimental de `CornerSearch` porque en la pose objetivo añadió trabajo sin cortar ramas. Durante el ensayo, el resultado coincidió con una enumeración independiente en 2.560 combinaciones de máscara y cupo. La cota también descartó el ejemplo sintético de las tres filas y permitió continuar cuando había un tile adicional.

| Variante en la pose 29 | Hasta 21 grandes | Hasta 20 grandes, límite de 20 s | Visitas con hasta 20 grandes | Cortes extra por precios |
|---|---:|---:|---:|---:|
| Actual | Factible en 805 ms | Agotó el tiempo | 20.922.427 | — |
| Filas, un tamaño | Factible en 807 ms | Agotó el tiempo | 17.856.305 | — |
| Filas ponderadas | Factible en 1.538 ms | Agotó el tiempo | 6.529.952 | 0 |

En el control factible, ambas variantes de filas visitaron exactamente 631.294 estados e hicieron 4.453 cortes simples. La diferencia de tiempo ahí refleja el coste adicional de mantener ambas cotas ponderadas. En el intento de 20 s, los conteos cubren tramos distintos del árbol y las tres variantes dejaron pendiente decidir la factibilidad.

En la pose 29 de EyeRock, la búsqueda mixta agotó 20 segundos intentando cubrir los píxeles con 22 tiles, de los cuales como máximo 20 pueden ser grandes. Propongo calcular cuánto exige cada fila al presupuesto de ambos tamaños. La regla funciona para cualquier silueta.

## Antes

La cota incremental de `CornerSearch.Find` cuenta tramos de 16 por fila y suma los mínimos de filas que no pueden compartir tile. En el ensayo mixto se activó con esta condición:

```csharp
if (trackRows && depth >= FirstRowPruneDepth && depth <= LastRowPruneDepth &&
    PackingBound(pendingRowBounds, large) > slots)
    return false;
```

Compara contra el número total de tiles disponibles. Dos ramas con el mismo total reciben el mismo trato aunque una disponga de menos tiles grandes.

## Después

Calcular cotas con tres pares de precios iniciales para `(8×8, 16×16)`: `(1, 1)`, `(1, 2)` y `(3, 4)`. Un precio es solo una unidad de cálculo. La búsqueda conserva su objetivo de minimizar el total y después el área.

Para cada precio y fila, recorrer los píxeles pendientes de derecha a izquierda. Desde el primer píxel pendiente de un tramo, un tile puede alinearse con ese píxel y cubrir todo lo que alcance hacia la derecha. La recurrencia para el coste mínimo de esa fila es:

```csharp
rowCost[i] = Math.Min(
    smallPrice + rowCost[nextAfter8[i]],
    largePrice + rowCost[nextAfter16[i]]);
```

`nextAfter8` apunta al primer píxel pendiente a partir de `x + 8` y `nextAfter16` al primero a partir de `x + 16`. El final vacío cuesta cero. La recurrencia permite ambos tamaños libremente. Los límites se aplican al comparar con el presupuesto del nodo.

Para cada par de precios, reutilizar `PackingBound` para elegir las filas separadas al menos 16 que den la mayor suma. Un tile puede contribuir en solo una de esas filas, por lo que la suma es una cota inferior del coste de completar la rama.

```csharp
int maxLarge = Math.Min(slots, largeLeft);
long available = (long)maxLarge * largePrice
    + (long)Math.Min(smallLeft, slots - maxLarge) * smallPrice;

if (PackingBound(pendingRowCosts[priceIndex], large) > available)
    return false;
```

Como el grande cuesta igual o más, llenar primero con tantos grandes como permita el cupo da el **máximo coste** que podría gastar una cobertura dentro de esos límites. Si el mínimo exigido supera ese máximo para cualquier par de precios, la rama es imposible. La igualdad permite continuar.

Al colocar o deshacer un tile, actualizar o restaurar solo las filas que toca. Para el primer ensayo, mantener la cota incremental desde la raíz de la búsqueda mixta y evaluarla entre las profundidades 4 y 7, tras las podas baratas. Mantener la cota por columnas y medir cuánto añade cada par de precios.

## Ejemplo

Tres filas separadas por 16 o más tienen dos píxeles cada una, separados horizontalmente por 10. Con precios de 1 por pequeño y 2 por grande, cubrir cada fila cuesta 2. La cota total es 6. Con tres tiles disponibles y un máximo de dos grandes, el presupuesto ponderado es como máximo 5. Se descarta la rama. La cota anterior solo habría exigido tres tiles y habría seguido explorando.

## Verificación

1. Comparar contra enumeración exhaustiva en máscaras pequeñas con cupos mixtos. Comprobar que ningún estado factible sea podado y que los costes incrementales coincidan con un recálculo tras colocaciones y retrocesos.
2. En la pose 29, repetir el intento de 22 tiles, máximo 20 grandes y máximo 4 pequeños, con **20 segundos por variante**. Comparar la búsqueda mixta actual, la cota por filas de un solo tamaño y la ponderada. Registrar cortes adicionales, tiempo de cálculo y si se decide la factibilidad.
3. Usar como control el presupuesto factible de 22 tiles con hasta 21 grandes. Verificar cobertura y cupos. Si una variante agota el tiempo, comparar también un subárbol fijo hasta terminar para evaluar trabajo y tiempo sobre la misma porción de búsqueda.
