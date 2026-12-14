# Cobertura exacta de EyeRock

Medí la DLL Release del A* y el prototipo con OR-Tools 9.15.6755, un hilo, capacidad de 128 bloques y las poses originales de 208×208. El prototipo recibió la cobertura que producen `InitialCover` y `CompactCover` de Dyxen. El A* también hace su propia mejora por franjas. Comprobé los píxeles, el cupo y los bytes de las coberturas del prototipo.

Cada celda indica **bytes / tiles**. Se hizo una ejecución por configuración y plazo. Son resultados observados, no medianas. El reloj de CP-SAT incluye construir el modelo y excluye leer el PNG y obtener la cobertura inicial.

| Pose | Cupo 8×8 | Plazo | A* | CP-SAT mixto | CP-SAT en dos fases |
|---|---|---|---|---|---|
| 4 | Libre | 1 s | 1600 / 17 | 1600 / 17 | 1536 / 48 |
| 4 | Libre | 5 s | 1600 / 17 | 1600 / 17 | 1536 / 48 |
| 12 | Libre | 1 s | 2464 / 23 | 2624 / 28 | 2624 / 28 |
| 12 | Libre | 5 s | 2464 / 23 | 2624 / 28 | 2528 / 79 |
| 29 | Libre | 1 s | 2816 / 22 | 2976 / 33 | 2976 / 33 |
| 29 | Libre | 5 s | 2816 / 22 | 2976 / 33 | 2784 / 87 |
| 4 | 4 | 1 s | 1632 / 15 | 1664 / 16 | — |
| 4 | 4 | 5 s | **1504 / 14, óptimo** | 1664 / 16 | — |
| 12 | 4 | 1 y 5 s | 2528 / 22 | 2816 / 25 | — |
| 29 | 4 | 1 y 5 s | 2816 / 22 | 3296 / 28 | — |

La primera fase, con solo tiles de 8×8, encontró 87 tiles en la pose 29. Eso mejora la cobertura del A* en una unidad de VRAM. Faltó demostrar ese mínimo para empezar la segunda fase y buscar una representación con menos tiles. El modelo mixto tampoco certificó ninguna de las tres poses. Preparar y cerrar modelos grandes también cuesta tiempo: algunas ejecuciones con plazo de 1 s alcanzaron 1,89 s de pared.

En Klobber Steel, pose 0, el A* demostró **576 bytes / 6 tiles** en 7–14 ms. El modelo mixto con cupo cuatro encontró esa misma combinación en la prueba de 5 s sin certificarla. En 100 comparaciones adicionales sobre máscaras pequeñas, el modelo coincidió con un enumerador independiente en bytes y tiles.

**Decisión.** Conservar el A* en Dyxen. La prueba no alcanzó la mejora de 3× en certificación. Los tiempos mezclan un prototipo Python con una aplicación .NET, por lo que no permiten atribuir toda la diferencia al solver. La mejora puntual en bytes sí se puede comparar directamente.

El ejecutable de prueba es `exact_cover.py`. Requiere Pillow y OR-Tools. Recibe la hoja horizontal, el índice de pose y un JSON con una cobertura inicial válida en forma de lista de tripletas `[x,y,tamaño]`. Por defecto usa el modelo mixto. La opción `--staged` activa las dos fases para cupo libre.
