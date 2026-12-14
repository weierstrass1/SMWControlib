# Prueba del Sprite Ripper con SM64EyeRock

El PNG original mide 41.392 × 208. El archivo hermano `SM64EyeRockProcessed.aseprite` confirma las dimensiones de cada pose y la cantidad: **199 poses de 208 × 208**, de izquierda a derecha.

## Implementación por esquinas · comparación de ocho poses

Medí las poses 0 a 7 del PNG original. Alterné la búsqueda anterior y la nueva, con una pasada de calentamiento y cinco mediciones por pose y configuración. El límite de **400 ms por intento** solo se aplica al ensayo. La tabla usa el máximo histórico de cuatro tiles pequeños. Los tiempos son medianas de la llamada a `Optimize`; en cada resultado comprobé el cupo y la cobertura de todos los píxeles de alfa 255.

| Pose (desde 0) | Anterior → esquinas, total de tiles | De ellos, 8×8 | Tiempo anterior → esquinas |
|---:|---:|---:|---:|
| 0 | 2 → 2 | 0 → 0 | 19,5 → 19,2 ms |
| 1 | 4 → 4 | 0 → 0 | 20,8 → 17,8 ms |
| 2 | 6 → 6 | 0 → 0 | 19,2 → 18,5 ms |
| 3 | 11 → 11 | 1 → 1 | 36,6 → 83,5 ms |
| 4 | 14 → 13 | 2 → 1 | 58,5 → 28,1 ms |
| 5 | 14 → pendiente | 0 → pendiente | 38,0 ms → agotó los 400 ms |
| 6 | 13 → 13 | 0 → 0 | 25,9 → 21,1 ms |
| 7 | 15 → 14 | 2 → 1 | 95,2 → 25,5 ms |

En las siete poses terminadas por ambas versiones, la suma de medianas bajó de **275,7 a 213,7 ms** (22 %). Incluyendo la espera de la pose 5, la muestra completa consumió aproximadamente **314 ms antes y 619 ms ahora**, y la nueva versión entregó una pose menos dentro del límite. Se repitieron las mismas ocho poses sin límite de pequeños: las siete terminadas dieron los mismos costes y la 5 volvió a agotar el tiempo.

**Cómo se conserva el óptimo.** La búsqueda usa los extremos de la primera fila pendiente. Cualquier tile que cubra el píxel elegido puede alinearse con esa fila. Entre colocaciones del mismo tamaño descarta las que cubren un subconjunto de otra. Primero encuentra el mínimo número de tiles usando grandes: cualquier pequeño se puede reemplazar por uno grande para esta primera pregunta. Fijado ese mínimo, busca el menor número de grandes que permite cubrir la pose respetando el cupo de pequeños. Eso minimiza el área en los empates. La cancelación interrumpe la búsqueda sin devolver una solución provisional.

**Verificación.** Un segundo algoritmo enumeró todos los orígenes legales, sin la regla de esquinas. Coincidieron cantidad y área en **3.328 casos**: todas las máscaras de 3×3 con tiles de lados 1 y 2, y casos reproducibles de 4×4 y 5×5 con lados 2 y 3, bajo cuatro cupos distintos. En EyeRock comprobé además que la ruta de Dyxen `FromSpriteSheetToFrames` conservó el número y los tamaños en las siete poses terminadas. Se retiró de esa ruta la reducción posterior que podía dividir un tile de 16×16 en dos pequeños. La prueba de Dyxen verificó la composición del frame con las DLL Release, sin comparar el render de la paleta.

Los apartados siguientes documentan el ensayo anterior de la heurística de píxeles separados sobre la hoja completa.

## Condiciones del ensayo

Comparé la búsqueda actual y la cota de píxeles separados en copias temporales compiladas con optimizaciones. Cada variante recibió un límite de cancelación cooperativa de 150 ms por pose. Se verificó que los tiles devueltos cubrieran todos los píxeles con alfa 255 y se fijó el máximo de cuatro tiles de 8×8, como en la configuración histórica. El control de hijos extra escribe en `CropNode.MaxAddedPerCycle`; la búsqueda activa de `TileOptimizer.Node.Expand` genera sus propios hijos y no consulta ese valor.

Medí la etapa `Optimize`, antes de `Reduce16x16Tiles`. Esta última puede dividir un tile grande en dos pequeños, cambiando tanto el conteo final como el cumplimiento del límite. Para comparar con el sprite exportado habrá que verificar también esa salida.

## Resultados sobre las 199 poses

| Resultado | Búsqueda actual | Con píxeles separados |
|---|---:|---:|
| Poses con cobertura válida | 46 | 70 |
| Poses interrumpidas por tiempo | 153 | 129 |
| Mínimo de tiles certificado independientemente | 11 | 12 |
| Mínimo de tiles y desempate por área certificados | 1 | 1 |
| Tiempo acumulado de los intentos, incluidos los interrumpidos | 27,82 s | 24,50 s |

Ambas variantes terminaron 45 poses en común. El certificado completo corresponde a la primera pose: dos tiles de 16×16. Las cotas se aplicaron a ambas salidas con la misma información geométrica. Las cifras de tiempo corresponden a una pasada con límite por pose, no a una extracción completa.

## Cómo distinguir cobertura válida y óptimo demostrado

- **Mínimo de tiles.** Si encuentro K píxeles que ningún tile puede cubrir por parejas y la solución usa K tiles, el mínimo está demostrado. Usé tanto una selección voraz de puntos separados como el grupo más numeroso de píxeles con iguales residuos X e Y módulo 16.
- **Desempate por área.** Para K tiles, minimizar el área equivale a maximizar cuántos son pequeños. Si hay A píxeles opacos y S tiles pequeños, se cumple `256K − 192S ≥ A`. Además, si C píxeles comparten los residuos X e Y módulo 8, `4K − 3S ≥ C`: un tile grande puede cubrir hasta cuatro de esos puntos y uno pequeño solo uno. Si la solución alcanza el máximo de pequeños permitido por estas cotas y el límite configurado, el desempate también está demostrado.
- **Tiempo agotado.** Una pose interrumpida queda pendiente. Una cobertura válida cuya cota todavía no coincide queda sin certificar. Ambas categorías deben permanecer visibles al comparar variantes.

## Siguiente experimento

Probar una búsqueda exacta de cobertura en las poses pendientes. Generar las colocaciones legales de ambos tamaños y elegir, en cada paso, el píxel sin cubrir con menos colocaciones disponibles. Para ese píxel hay que explorar todas las alternativas que puedan mejorar la mejor cobertura conocida. Una solución rápida inicial permite descartar ramas solo cuando su cota demuestra que tampoco pueden mejorar el desempate.

La prueba completa debe incluir también una corrida sin el límite artificial de cuatro pequeños. El óptimo bajo ese límite y el óptimo sin él pueden diferir. Para aceptar una mejora, registrar por pose el tiempo, el par de costes y la evidencia de optimalidad. El promedio del sheet oculta precisamente las poses que frenan el ripper.
