# Priorizar VRAM en el Sprite Ripper

## Resultado

El Sprite Ripper compara primero los bloques de 16×16 reservados en VRAM. Hasta cuatro tiles pequeños comparten un bloque y el bloque parcial se cuenta entero. En empate, gana la cobertura con menos tiles. Si también empatan en cantidad, gana la que transfiere menos bytes. La cobertura inicial se compacta antes de la búsqueda exacta, que puede gastar tiles adicionales dentro del cupo.

Con una sola franja de 6×14, el grande y los dos pequeños reservan un bloque, así que se conserva el grande. Con dos franjas separadas, cuatro pequeños comparten un bloque y ganan frente a dos grandes que reservan dos bloques. Con cupo de dos pequeños se conservan los dos grandes.

La fórmula de bytes y de bloques coincidió con la salida de Dyxen en 110 combinaciones de tamaños. La búsqueda coincidió con un verificador exhaustivo en 2.560 combinaciones de máscara y cupo. Dyxen compiló en Release.

| Pose de EyeRock | Tiles totales | De 8×8 | Bloques de VRAM | Bytes exportables | Estado con 5 s |
|---:|---:|---:|---:|---:|---|
| 1 | 2 | 0 | 2 | 256 | Óptimo |
| 12 | 18 | 0 | 18 | 2.304 | Mejor cobertura encontrada |
| 29 | 22 | 1 | 22 | 2.720 | Mejor cobertura encontrada |

Se comprobó la cobertura de las tres poses con cupo de cuatro pequeños. En la 29 se obtuvo la misma mezcla que en la prueba anterior. Este ensayo aún no demuestra que sea óptima bajo el nuevo criterio de VRAM.

Elegir la cobertura completa que use **menos VRAM** dentro del cupo de 8×8. Si dos coberturas usan la misma VRAM, elegir la de **menos tiles**. Aplicar el mismo criterio cuando vence el plazo.

## Antes

`TileOptimizer.OptimizeWithin` conserva primero la cobertura con menos tiles. A igualdad de cantidad, prefiere más 8×8.

```csharp
if (best != null && (tiles.Count > best.Count ||
    (tiles.Count == best.Count && countSmall <= bestSmall))) return;
```

Así, un 16×16 gana contra dos 8×8 aunque gran parte del tile esté vacía. El importador también dejó de aplicar la reducción que convertía esos tiles grandes.

## Después

**Medir el espacio exportado.** Compartir el cálculo del empaquetado entre el selector de coberturas y la ruta que genera el recurso. Un 8×8 4 bpp contiene 32 bytes y un 16×16 contiene 128. El coste de comparar una pose debe incluir también el relleno que exige su formato. Verificar la medición contra los tamaños de transferencia y la reserva de VRAM del formato de salida. La capacidad gráfica seleccionada y el máximo de 8×8 siguen siendo límites obligatorios.

```csharp
if (!FitsCapacity(candidate) || candidate.SmallCount > smallLimit)
    return;

if (best == null || candidate.VramBytes < best.VramBytes ||
    (candidate.VramBytes == best.VramBytes && candidate.TileCount < best.TileCount))
    best = candidate;
```

**Compactar desde la primera cobertura.** Antes de profundizar en la búsqueda, probar reemplazar cada 16×16 por uno o dos 8×8. Revisar los píxeles que quedarían pendientes al retirar ese tile, teniendo en cuenta la cobertura de sus vecinos. Aceptar el cambio solo si preserva la cobertura, respeta el cupo y mejora el coste de la pose completa.

```csharp
var required = OpaquePixelsOutsideCoverage(otherTiles);
foreach (var replacement in SmallTileCovers(required, maxTiles: 2))
    RememberIfBetter(otherTiles.Concat(replacement));
```

Por ejemplo, si los píxeles necesarios de un grande caben en dos 8×8, se pasa de 128 a 64 bytes de gráficos de tiles y se gasta una entrada adicional de dibujo. Si el relleno hace que ambas poses ocupen la misma VRAM, se conserva el grande. Con cupo de cero 8×8 se buscan exclusivamente grandes.

**Cambiar el objetivo de la búsqueda.** La solución de mínimo número de tiles puede servir como cobertura inicial. La búsqueda posterior debe poder explorar coberturas con más tiles totales si caben en el cupo y aún pueden reducir la VRAM. Sustituir la poda por cantidad por una cota inferior de espacio y usar el número de tiles para desempatar. Una cota inicial segura suma las unidades gráficas de los tiles puestos al redondeo hacia arriba de los píxeles pendientes divididos por 64. Cada unidad representa 32 bytes. El relleno puede elevar el coste efectivo. Si se agota el tiempo, devolver la mejor cobertura guardada e indicar si su coste quedó certificado. La compactación local por sí sola todavía no certifica el óptimo.

## Pruebas

- Usar una mancha de 6×7 que quepa en un 8×8 y una franja de 6×14 que quepa en dos. Repetir con cupos de 0, 1 y 2 y comprobar que se cubren todos los píxeles.
- Probar un empate por relleno. Verificar que se escoja la cobertura de menos tiles.
- Comparar contra enumeración exhaustiva en máscaras pequeñas con el nuevo orden de costes.
- Comparar ambas versiones en una muestra corta de EyeRock, incluida la pose 29. Registrar bytes exportados, VRAM reservada, cantidad de cada tamaño y estado al vencer el plazo. La mezcla de 21 grandes y un pequeño queda como referencia de la búsqueda anterior, que priorizaba el mínimo total.
