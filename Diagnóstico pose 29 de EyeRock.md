# Pose 29 de EyeRock

## Prueba en CPU por recolocación local

Partí de la cobertura verificada de 21 grandes y un pequeño. Retiré grupos de tiles, conservé fijos los demás y busqué exactamente si el sobrante se podía cubrir con el mismo número de tiles y dos pequeños en toda la pose. Verifiqué la cobertura inicial contra la máscara de Dyxen antes de empezar.

| Tiles retirados | Subproblemas distintos comprobados | Resultado |
|---:|---:|---|
| 1 a 4 | 9.107 | Ninguna sustitución válida |
| 5 | 1.931 | Ninguna en la muestra |
| 6 | 1.968 | Ninguna en la muestra |
| 7 | 205 intentados | Agotó los 20 s acumulados de la prueba aleatoria |

La primera fila agotó todas las combinaciones de hasta cuatro tiles en 4,86 s, omitiendo subproblemas equivalentes y presupuestos imposibles. Las siguientes filas usaron una muestra reproducible de hasta 2.000 selecciones por tamaño. Esto descarta una reparación local de hasta cuatro tiles para esa cobertura concreta. Deja abierta la posibilidad de una recolocación más amplia, otra cobertura inicial o un resultado mejor por búsqueda global.

También probé las tres rotaciones y los cuatro reflejos de la máscara con el buscador actual. El cambio de orientación altera qué borde se procesa primero. Los siete intentos agotaron 20 s cada uno sin decidir si caben dos pequeños.

En una copia instrumentada, amplié la caché de estados imposibles de 32.768 a 262.144 entradas. En 20 s pasó de 68 vaciados y 682.800 aciertos a 7 vaciados y 786.489 aciertos. Ambos intentos quedaron abiertos. Como las pruebas se limitaron por tiempo y hubo otros ensayos activos, los conteos no establecen una mejora de velocidad. El código de producción conserva su configuración.

## Prueba con OR-Tools en CPU

Modelé la pose como un problema de cobertura con 22 tiles totales, hasta cuatro pequeños y un presupuesto de grandes. De 12.271 colocaciones con cobertura distinta por tamaño quedaron 6.634 tras eliminar colocaciones del mismo tamaño que cubrían un subconjunto. De 4.004 píxeles opacos quedaron 3.155 restricciones. Una restricción se eliminó si cubrir otro píxel ya garantizaba cubrir ese. El prototipo tardó 16,07 s en preparar la primera corrida y 7,62 s después de acotar el recorrido a los píxeles de cada colocación.

| Caso | Resultado | Tiempo de CP-SAT |
|---|---|---:|
| Hasta 20 grandes, requiere al menos dos pequeños | Indeterminado | 21,58 s |
| Hasta 21 grandes, requiere al menos un pequeño | Indeterminado | 20,09 s |
| Hasta 21 grandes, con la cobertura conocida como pista | Factible, cobertura verificada | 5,18 s |

Configuré ocho trabajadores y 20 s por intento. La cancelación superó ligeramente ese límite. Para el control, TileOptimizer encontró 21 grandes y un pequeño en 3,15 s. Comprobé que su cobertura se podía representar con las colocaciones reducidas y verifiqué que la respuesta de CP-SAT cubriera los 4.004 píxeles y respetara los cupos. El estado `OPTIMAL` de CP-SAT corresponde a un modelo de factibilidad sin objetivo y confirma ese presupuesto. La posibilidad de dos pequeños sigue abierta.

Este ensayo no mostró una ventaja sobre TileOptimizer para la pose 29. Las mediciones son en CPU y no se midió una implementación en GPU.

## Medición de las podas en la búsqueda mixta

Comparé cuatro variantes en una copia temporal compilada con optimizaciones. Aislé el intento de cubrir la pose 29 con **22 tiles totales, hasta 20 grandes y hasta 4 pequeños**. Como 22 es el mínimo global, el intento exige al menos dos pequeños. Las variantes se ejecutaron en serie con 20 s de cancelación cooperativa por intento. En la comparación de sobrantes, solo se descartó por inclusión entre estados que habían gastado la misma cantidad de cada tamaño.

| Variante | Resultado | Visitas a la búsqueda | Cortes por filas | Sobrantes tras dos tiles | Cortes extra por diferencias |
|---|---|---:|---:|---:|---:|
| Actual | Agotó 20 s | 20.988.691 | — | — | — |
| Filas | Agotó 20 s | 17.784.127 | 172.137 | — | — |
| Sobrantes | Agotó 20 s | 21.849.122 | — | 283 → 119 | 0 |
| Ambas | Agotó 20 s | 19.921.028 | 194.263 | 283 → 119 | 0 |

Las visitas incluyen llamadas que otras cotas o la caché descartaron. A tiempo fijo, cada variante puede recorrer porciones distintas del árbol. Estos conteos muestran los cortes directos y el tamaño de la frontera. Para afirmar que una variante termina antes haría falta que decida la factibilidad o que ambas recorran el mismo subárbol hasta terminar.

Como control, repetí con hasta 21 grandes, lo que exige al menos un pequeño. Las cuatro variantes encontraron una cobertura. Filas redujo las visitas de 757.079 a 631.294 y el tiempo observado de 863 a 774 ms. Sobrantes tardó 948 ms y ambas juntas 765 ms. Son mediciones de una pasada.

**Conclusión.** La inclusión elimina el 58 % de los sobrantes iniciales, pero el coste restante sigue siendo de millones de visitas. La cota por filas corta ramas, aunque sigue tratando cada tile pendiente como si pudiera alcanzar 16×16. La cota por diferencias también usa solo el alcance de 16×16. Ninguna de las dos aprovecha directamente que parte del presupuesto restante debe cubrirse con 8×8. Para este cuello de botella queda por medir una cota por filas sensible a ambos tamaños.

## Diagnóstico confirmado con el optimizador actual

**La pose requiere un mínimo de 22 tiles. Con 8×8 habilitados, el cuello de botella reproducido está en el desempate por área.** Corté la pose con `ImageProcessor.GetFrames`, igual que Dyxen, y llamé a `TileOptimizer.Optimize` desde las DLL Release. Cada llamada completa tuvo un límite de 8 s. Verifiqué cobertura de alfa 255 en las llamadas que terminaron.

| Máximo de 8×8 | Resultado | Tiempo del optimizador |
|---|---|---:|
| 0 | 22 grandes | 1,49–2,10 s en dos pasadas |
| 1 | 21 grandes y 1 pequeño | 2,25 s |
| 4 | Agotó el tiempo | 8,02 s |
| Sin límite | Agotó el tiempo | 8,01 s |

### Qué tarda en cada etapa

En pruebas aisladas de `CornerSearch.Find`, la primera etapa descartó 20 grandes en 56 ms y 21 grandes en **1,76 s**. Encontrar la cobertura de 22 grandes tomó 77 ms. Eso demuestra el mínimo de 22 también para combinaciones de tamaños, porque un 16×16 puede cubrir todos los píxeles de un 8×8 colocado en el mismo origen.

Con cupo de cuatro pequeños, el primer intento del desempate busca **como máximo 20 grandes para completar los 22 tiles**, lo que exige al menos dos pequeños. Ese intento por sí solo agotó **2,5 s**. Con cupo ilimitado, la primera prueba del desempate, con máximo de 11 grandes, cae de inmediato por área. La llamada completa sigue agotando los 8 s. No se midió individualmente cada presupuesto posterior del modo ilimitado.

Hay dos diferencias en el código. El desempate admite colocaciones de ambos tamaños y llama a `Find` con `trackRows = false`, lo que desactiva la poda incremental por filas y también la comparación de sobrantes de dos niveles. Las cotas de área, columnas y puntos separados siguen activas. Las mediciones aíslan el coste del desempate. Falta medir cuánto aporta cada una de esas diferencias.

El resultado anterior de 400 ms solo probaba que el presupuesto de 21 no se decidía en ese intervalo. Esta prueba más larga sí lo descarta y reproduce el efecto de bajar el cupo de 8×8. Los apartados siguientes conservan los ensayos anteriores.

## Qué haría distinto en la punta

La fila más alta solo tiene cinco píxeles opacos (X 33 a 37 respecto al rectángulo de la silueta). En la fila 3 ya ocupa X 32 a 51 y en la 7 ocupa X 31 a 57. La punta se ensancha antes de completar las 16 filas del primer tile. Moverlo a la derecha captura más del lado que crece, pero pierde píxeles del izquierdo. Por eso las 16 colocaciones iniciales dejan coberturas incomparables.

Si eligiera un píxel a mano para empezar, probaría el borde izquierdo en **(0, 26)** respecto a la silueta. Entre los dos extremos de cada fila original, es el que encontré con menos alternativas. Tiene **8 colocaciones útiles** de 16×16 al eliminar coberturas iguales o contenidas. Ambos extremos de la fila más alta tienen **16**. La búsqueda por esquinas elige entre estos dos últimos extremos. El intento global que la precede sí considera otros píxeles, pero vuelve a la búsqueda por esquinas si agota sus ocho expansiones. Elegir un píxel interior o lateral requiere mantener la máscara completa, ya que puede dejar huecos en una columna.

### Poda medida tras varias colocaciones

Enumeré un prefijo corto usando los dos extremos de la primera fila pendiente, con máscaras exactas y tiles de 16×16. Apliqué la poda por inclusión entre estados de igual profundidad antes de generar el siguiente nivel. La prueba aisló la geometría y omitió las cotas por presupuesto y la caché de producción.

| Tiles colocados | Estados generados | Sobrantes distintos | Tras descartar sobrantes contenidos por otro mejor |
|---:|---:|---:|---:|
| 1 | 16 | 16 | 16 |
| 2 | 192 | 192 | 72 |
| 3 | 793 | 793 | 358 |

A los dos tiles se pueden descartar **120 de 192 estados (62,5 %)** aunque todos los sobrantes sean distintos. En esos casos, otra rama que gastó dos tiles cubrió todos los píxeles que esa rama cubrió y algunos más. A los tres tiles se descartan otros **435 de 793** de la frontera ya reducida. La comparación usa toda la silueta, incluidas las zonas fuera de la punta.

La mejora que probaría primero es **generar dos niveles por adelantado en la búsqueda de 21 tiles grandes**, comparar sus sobrantes y continuar solo con los que nadie domina. La representación actual permite hacer la comparación sin giros ni máscaras completas: si el primer píxel pendiente de A está a la misma altura o más abajo que el de B en **todas** las columnas, A deja un subconjunto de lo pendiente en B. A igual presupuesto, se puede descartar B. La caché actual solo reutiliza estados iguales. Este ensayo mide la reducción de candidatos, todavía sin una medición del coste de comparar estados ni una decisión sobre si 21 tiles alcanzan.

El cuello de botella observado es decidir si se puede cubrir la pose con **21 tiles**. Encontrar una cobertura válida de **22 tiles de 16×16** tomó **101 ms** en un intento directo. Para declarar 22 como óptimo aún hay que descartar 21 y resolver el desempate por área.

## Configuración y geometría

Probé el índice 28 del PNG, que el diálogo muestra como pose 29. Usé **No limits** para los 8×8. Los controles de hijos extra y heurística escriben en `CropNode`. La ruta activa de `TileOptimizer` no consulta esos valores, por lo que **0 hijos extra y heurística 1** tienen el mismo efecto que cualquier otro valor de esos dos controles.

| Pose | Píxeles opacos | Límites de la silueta | Búsqueda completa |
|---:|---:|---:|---|
| 28 | 3.570 | 67 × 91 | 18 tiles en 81 ms |
| 29 | 4.004 | 76 × 99 | Agotó 1 s |
| 30 | 4.004 | 79 × 94 | Agotó 1 s |

## Prueba por cantidad de tiles

Ejecuté por separado la primera etapa de `CornerSearch` con un máximo de 400 ms por intento. Para decidir la cantidad mínima, basta buscar con 16×16 porque cualquier tile de 8×8 se puede reemplazar por uno de 16×16.

| Presupuesto | Resultado |
|---:|---|
| 19 | Imposible en menos de 1 ms |
| 20 | Imposible en 56 ms |
| 21 | Agotó el tiempo sin decidir |
| 22 | Encontró cobertura en 101 ms |

La cota inicial de la pose 29 es 19. El algoritmo sube el presupuesto de uno en uno y se queda explorando las colocaciones con 21. La pose 28 ya tiene una cota geométrica de al menos 18 y la búsqueda completa encuentra una cobertura de 18. La diferencia decisiva en esta prueba es el coste de cerrar la brecha entre la cota y una cobertura válida.

Para el próximo experimento, el caso que conviene aislar es **factibilidad con 21 tiles de 16×16**. Una poda más fuerte tendría que reducir ese árbol o elevar la cota demostrable. Encontrar rápido una cobertura de 22 por sí solo deja abierta la misma pregunta. Con estas pruebas, el mínimo certificado queda entre **21 y 22**.

## Dónde crece el árbol de 21 tiles

Instrumenté una copia temporal de `CornerSearch` y cancelé cada intento a los 400 ms. La profundidad indica cuántos tiles ya están colocados. En una de las pasadas de referencia:

| Profundidad | Estados visitados | Estados expandidos | Hijos generados |
|---:|---:|---:|---:|
| 0 | 1 | 1 | 16 |
| 2 | 99 | 99 | 1.077 |
| 3 | 1.074 | 871 | 9.914 |
| 4 | 9.908 | 2.667 | 30.587 |
| 5 | 30.578 | 7.757 | 79.358 |
| 6 | 79.357 | 16.010 | 91.547 |
| 7 | 91.545 | 15.797 | 58.990 |

La raíz conserva **16 posiciones**. La multiplicación empieza en los primeros tres tiles, cuando casi todos los estados pasan las cotas. La poda por columnas ya corta 6.127 visitas en profundidad 4 y 17.147 en profundidad 5. La cota simple por área no cortó ninguna visita en esta pasada.

## Qué habría podado la cota por filas

En una pasada de observación recalculé los tramos horizontales de los píxeles pendientes después de las podas actuales y la caché. Seleccioné filas separadas por al menos 16 píxeles y sumé sus mínimos. Registré los cortes posibles mientras la búsqueda seguía su orden original.

| Tiles ya colocados | Estados que la búsqueda expandió | La cota por filas habría cortado |
|---:|---:|---:|
| 4 | 1.330 | 499 |
| 5 | 3.413 | 1.994 |
| 6 | 5.634 | 3.215 |
| 7 | 5.167 | 2.018 |

Al activar el descarte, la primera pasada cortó **7.077 estados adicionales**. Las dos pasadas con la poda activada agotaron el presupuesto. Como el cálculo recorrió la máscara pendiente en cada llamada, estos ensayos muestran dónde se puede podar y dejan pendiente medir una ganancia neta de tiempo. La comparación por tiempo fijo también recorre porciones distintas del árbol.

El siguiente ensayo sería aplicar esta cota en profundidades **4 a 7** y actualizar únicamente las filas tocadas al colocar o deshacer un tile. Así se prueba el tramo donde más alternativas evita sin pagar un recorrido de la máscara en cada estado. La prueba mantuvo la configuración de la primera etapa con tiles de 16×16 y dejó intacto el algoritmo de producción.
