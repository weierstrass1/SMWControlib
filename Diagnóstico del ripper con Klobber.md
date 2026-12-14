# Por qué tardan los barriles de Klobber

Medí las poses 0, 2 y 4 de seis barriles en celdas de 112×112, permitiendo cualquier cantidad de tiles de 8×8. La comparación usa la DLL de Dyxen. Los tiempos corresponden al buscador y pueden variar entre ejecuciones.

| Barril | Búsqueda directa por esquinas, poses 0 / 2 / 4 | VRAM óptima, en bytes |
|---|---|---|
| Normal | 761 / 785 / 262 ms | 608 / 608 / 576 |
| Skull | 38 / 22 / 83 ms | 608 / 608 / 608 |
| Steel | Las tres superaron 2 s | Sin certificar |
| Weak | 4 / 4 / 118 ms | 608 / 608 / 608 |
| Oil | 20 / 37 / 3 ms | 608 / 608 / 608 |
| TNT | 3 / 3 / 216 ms | 608 / 608 / 576 |

La ruta actual agotó 600 ms en las 18 muestras. En la prueba directa medí la construcción de `CornerSearch` y `ImproveGraphics`, después de darle la misma cobertura inicial compactada. La comparación distingue rutas y calidad. Los presupuestos diferentes y la exclusión de la preparación inicial impiden interpretar la tabla como una aceleración exacta de extremo a extremo.

## Qué ocurre

1. En `TileOptimizer.OptimizeWithin`, superar 32 píxeles visibles en cualquiera de los ejes activa una primera búsqueda de cantidad de tiles. Puede consumir hasta la mitad del plazo. Sus soluciones ayudan a conseguir una cobertura, pero con ambos tamaños habilitados todavía queda por demostrar el mínimo de VRAM.
2. La segunda búsqueda, `TileCoverSearch.Search`, representa el lienzo completo. Por cada nodo expandido recorre los 12 544 píxeles y crea dos tablas de 113×113 enteros, unos 100 KiB entre ambas. Un barril normal de 30×40 tiene apenas 1 200 posiciones en su rectángulo visible. También se vuelven a generar candidatos para elegir el píxel con menos opciones.
3. La poda de VRAM usa principalmente el área restante. En el barril normal de la pose 0 hay 938 píxeles. Dividir por 64 y redondear da una cota de 15 unidades de 32 bytes, mientras que el óptimo comprobado es 19. La diferencia deja abiertas búsquedas para presupuestos de 480, 512, 544 y 576 bytes. La cota ignora dónde quedan los huecos y los bordes. El código confirma estos costos, aunque esta medición no atribuye un porcentaje de CPU a cada uno.

## Qué cambiaría

Primero enviaría las poses compactas y angostas directamente a la búsqueda por presupuesto de VRAM. Usa un perfil por columnas para representar lo que falta y aplica cotas geométricas. Ya mejoró la pose 4 del barril normal de 608 a 576 bytes y certificó ese resultado. Mediría también poses rotadas antes de fijar los umbrales de ancho y alto.

Después recortaría la máscara de la búsqueda general al rectángulo opaco, conservando el desplazamiento para devolver cada tile a su posición original y validando las colocaciones legales junto a los bordes. Para Steel mediría cuántos nodos gasta por presupuesto y orientación. Si el tiempo se concentra en descartar presupuestos imposibles, probaría cotas por filas además de las existentes por columnas y comprobaría si reducen los nodos lo suficiente para pagar su costo.
