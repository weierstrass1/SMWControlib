# Un solo A* para el Sprite Ripper

Propongo que todas las poses entren por el mismo buscador. Una pose pequeña debería terminar pronto porque tiene pocas decisiones útiles o porque su primera cobertura alcanza una cota demostrable. El tamaño visible determina cuántos datos procesa cada nodo.

## Antes y después

Hoy `TileOptimizer.OptimizeWithin` elige la estrategia según el rectángulo visible. El flujo simplificado es:

```csharp
if (bounds.Width <= 32 && bounds.Height <= 32)
    cornerSearch.ImproveGraphics(...);
else
{
    cornerSearch.Solve(...);  // Primero minimiza cantidad de tiles.
    tileCoverSearch.Solve(..., prioritizeVram: true);
}
```

La propuesta conserva la cobertura inicial compactada y usa su costo como techo desde el primer nodo. Este es el flujo propuesto en pseudocódigo:

```text
mejor = cobertura inicial completa, si cumple los límites
encolar el sobrante inicial con su cota
mientras haya nodos abiertos:
    si la menor cota de la cola alcanza el costo de mejor: devolver mejor como óptima
    si vence el plazo: devolver la mejor cobertura completa encontrada, si existe
    sacar el nodo de menor cota
    elegir el píxel con menos colocaciones útiles
    generar los hijos legales y descartar los dominados
    para cada hijo:
        si cubre toda la pose: actualizar mejor
        si quedan píxeles y la cota permite mejorar: encolar
al vaciarse la cola: devolver mejor como óptima, o indicar que ninguna cobertura cabe
```

Una pose vacía devuelve cero tiles. Si vence el plazo sin cobertura válida, se informa esa situación. Stop y Cancel conservan su semántica de usuario.

## Cómo elegir el píxel y abrir ramas

1. Representar solo el rectángulo opaco con filas de bits y guardar su origen dentro de la celda. Precalcular las colocaciones legales de 8×8 y 16×16 y qué píxeles toca cada una. Un tile puede sobresalir del rectángulo opaco dentro de los límites permitidos por el ripper. Recortar la máscara tampoco debe mover la pose exportada.
2. Para cada píxel candidato, contar las **coberturas distintas del sobrante**. Dos posiciones del mismo tamaño que cubren exactamente los mismos píxeles pendientes producen el mismo hijo. Se conserva una posición reproducible. Para acelerar el conteo, examinar primero extremos y bordes, y dejar de contar un píxel cuando ya no puede ganar. Encontrar una única opción permite ramificar de inmediato.
3. Si una esquina tiene una cobertura útil de 8×8 y otra de 16×16, abrir dos ramas. Si otras posiciones alcanzan píxeles distintos, conservarlas hasta demostrar dominancia. Repetir la selección sobre la nueva máscara, donde pueden aparecer esquinas nuevas.

**Ejemplo de tile forzado.** Un píxel aislado que ningún tile puede compartir con el resto necesita un solo tile. Si los 8×8 son ilimitados, uno de 8×8 cuesta 32 bytes y resuelve el componente. Con un único 8×8 disponible para toda la pose, usarlo ahí consume un recurso que podría ahorrar más en otra zona. En ese caso se conservan las dos opciones o se resuelve explícitamente el reparto del cupo.

## Cuándo descartar un hijo

**Regla inicial, barata y exacta.** Se puede eliminar B si el sobrante de A está contenido en el de B, A lleva un costo igual o mejor en el orden (VRAM, tiles) y ha consumido como máximo tantos 8×8 como B. Toda continuación de B también termina A. Aplicar esta comparación primero entre hermanos. Para sobrantes idénticos alcanzados desde otros padres, guardar los estados que todavía ofrecen una ventaja de costo o de cupo.

**Regla para diferencias locales.** Si las máscaras son incomparables, separar la parte común y las dos diferencias. Usar la comparación local solo cuando ninguna colocación legal pueda cubrir simultáneamente una diferencia y la parte común. En ese caso se pueden comparar las terminaciones locales sumadas al costo de cada rama, incluyendo su consumo de 8×8. Con cupo finito, cada alternativa de B debe tener una alternativa de A igual o mejor que deje al menos el mismo cupo para el resto. Si esta prueba es cara, conservar ambos hijos.

**Ejemplo.** Dos píxeles juntos y ocho píxeles juntos pueden costar exactamente un tile de 8×8 en ambos casos. Si las zonas están aisladas y el prefijo cuesta lo mismo, cualquiera de esas ramas sirve. Si una diferencia exige dos tiles de 8×8 y la otra solo uno, la segunda ahorra 32 bytes. Si uno de los dos tiles puede cubrir también parte del sobrante común, esa cuenta local pierde validez.

## Prioridad y prueba de optimalidad

Ordenar la cola por el par **(unidades de VRAM usadas + mínimo pendiente, tiles usados + mínimo pendiente)**. Un tile de 8×8 cuesta una unidad de 32 bytes y uno de 16×16 cuesta cuatro. La segunda componente desempata la primera.

Para VRAM, partir del mayor entre el área opaca restante dividida por 64, redondeada hacia arriba, y una cota geométrica. Por ejemplo, en una columna se puede calcular el costo mínimo de cubrir sus píxeles con intervalos de 8 y 16, de costos 1 y 4. Las cotas de columnas separadas por al menos 16 píxeles pueden sumarse porque ningún tile alcanza ambas. Hacer lo mismo por filas y tomar el máximo entre ambas orientaciones. Para cantidad de tiles, usar el mayor entre el área dividida por 256, redondeada hacia arriba, y cualquier conjunto de píxeles pendientes que obligatoriamente requieran tiles distintos.

Las cotas que miden la misma superficie se combinan por máximo salvo que se demuestre independencia. Una preferencia de exploración puede desempatar nodos. Para certificar el resultado se usa siempre la cota admisible. Reabrir un sobrante cuando llega con mejor costo o con una combinación de costo y cupo aún no explorada.

## Cómo decidir si la mejora merece integrarse

- Comparar el ripper actual y el propuesto desde la misma entrada, con idénticos límites y la misma compilación. Medir tiempo hasta la primera cobertura, hasta la mejor y hasta demostrar el óptimo. Registrar también nodos expandidos, descartes por cada regla y máximo de nodos en cola. Esto permite ver si la poda ahorra más trabajo del que cuesta.
- Repetir las poses 0, 2 y 4 de los seis barriles de Klobber en sus celdas de 112×112, además de pies y cabeza. Como objetivo inicial, certificar esas poses de barril en menos de un segundo cada una y mantener los pies en el orden de milisegundos. En el barril normal ya hay referencias de 608, 608 y 576 bytes. Steel sigue siendo la prueba abierta. Medir también la pose rotada para detectar sesgos por orientación.
- Verificar cobertura píxel por píxel, coordenadas, VRAM, desempate por tiles y cupo de 8×8. Contrastar máscaras pequeñas con enumeración exhaustiva independiente, incluyendo cupos 0, 1 e ilimitado y zonas que comparten tiles. Probar la poda local activada y desactivada sobre las mismas entradas.
- Integrar primero el A* con deduplicación y dominancia por inclusión. Medir después la poda de diferencias aisladas por separado. Una cobertura al vencer el plazo se etiqueta como mejor encontrada. Solo una prueba completa autoriza marcarla como óptima.
