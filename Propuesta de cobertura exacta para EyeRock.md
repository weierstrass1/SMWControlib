# Propuesta para acelerar el Sprite Ripper en EyeRock

Probar un modelo de cobertura exacta con Google OR-Tools CP-SAT fuera de la aplicación. La decisión de integrarlo dependerá del tiempo que tarde en devolver **una cobertura completa y demostrar su optimalidad**, tanto en VRAM como en cantidad de tiles. La misma formulación sirve para cualquier pose.

## Dónde se pierde el tiempo

En la pose 29 de EyeRock, con celda de 208×208, cupo ilimitado de 8×8 y un segundo, el A* expandió 5.244 estados y dejó 74.156 en cola. Su cota inferior pasó de 2.240 a 2.272 bytes. La mejor cobertura seguía en 2.816 bytes. La prioridad es reducir esa diferencia. La cifra de 2.816 es una cobertura conocida, no un óptimo demostrado.

## Antes y después

Hoy el ripper genera una cobertura inicial y llama al buscador mixto:

```csharp
new CornerSearch(bitmap, small, large, limit, token).SearchVram(
    (long)maxBlocks * 4, best, bestSmall, remember);
```

El siguiente pseudocódigo muestra el cambio propuesto. Ambos pasos comparten el plazo de la pose y publican las coberturas completas en cuanto las encuentran.

```text
mejor = cobertura inicial válida
si el cupo de tiles pequeños es ilimitado:
    minimizar cantidad de tiles usando solo 8×8
    guardar también las soluciones válidas de esta búsqueda
    si demuestra el mínimo U y queda tiempo:
        permitir ambos tamaños, fijar VRAM = U y minimizar cantidad de tiles
si hay cupo finito:
    permitir ambos tamaños desde el inicio y aplicar el cupo
    minimizar primero VRAM y después cantidad de tiles
al vencer el plazo, devolver la mejor cobertura válida registrada
```

### Por qué funciona con 8×8 ilimitados

Un tile de 16×16 ocupa cuatro unidades de 32 bytes. Sus cuatro cuadrantes de 8×8 cubren los mismos píxeles por el mismo costo. Además, toda cobertura de 8×8 ya es una cobertura mixta válida. Por tanto, ambos problemas tienen el mismo mínimo de VRAM. En los bordes del lienzo solo necesitamos los cuadrantes que alcanzan píxeles opacos y debemos respetar las posiciones que admite el exportador.

**Ejemplo.** Un bloque opaco de 16×16 requiere cuatro unidades. El primer paso certifica 128 bytes con cuatro tiles pequeños. El segundo encuentra un tile de 16×16 por esos mismos 128 bytes. Debe poder cambiar **todas** las posiciones: otra distribución de los 8×8 puede admitir un mejor desempate. La cobertura inicial mixta también participa en la comparación, así que una solución de cuatro tiles nunca desplaza a otra de un tile y los mismos bytes.

### Qué cambia con máximo cuatro tiles de 8×8

El modelo mixto incluye el cupo desde el principio. Por ejemplo, cinco píxeles separados entre sí por al menos 16 píxeles en X requieren cinco tiles distintos. Con cupo ilimitado cuestan 160 bytes. Con máximo cuatro pequeños, el mínimo sube a 256 bytes: cuatro pequeños y uno grande. El mínimo sin cupo sigue siendo una cota inferior segura para el modelo restringido.

## ¿Encuentra siempre el óptimo si se deja terminar?

**Sí, para el modelo propuesto.** La pose tiene un número finito de colocaciones legales. Cada solución del ripper corresponde a una selección de esas colocaciones y cada selección aceptada cubre todos los píxeles, cumple el cupo y cabe en VRAM. Si el solver exacto termina con estado `OPTIMAL`, obtiene primero el menor número de bytes posible y, entre las soluciones con esos bytes, la menor cantidad de tiles. Con cupo ilimitado, la equivalencia de los cuatro cuadrantes garantiza que fijar el mínimo de la primera fase conserva al menos una solución óptima de la segunda. Con cupo finito se resuelve directamente el problema mixto. Si ninguna selección es válida, puede certificar `INFEASIBLE`.

Esto requiere enumerar todas las colocaciones legales o demostrar que las descartadas son redundantes. Una configuración para buscar hasta demostrar el óptimo debe desactivar el plazo y cualquier tolerancia positiva de optimalidad. Una interrupción con estado `FEASIBLE` solo certifica que la cobertura devuelta es válida.

## Ejemplo completo: una plataforma opaca de 18×16

El gráfico ocupa las columnas 0 a 17 y las filas 0 a 15. El origen de cada tile se expresa como `(x,y)`.

1. **Demostrar los bytes.** Marquemos los seis píxeles que combinan las columnas 0, 8 y 16 con las filas 0 y 8. Un tile de 8×8 alcanza como máximo una marca. Por eso hacen falta al menos seis tiles pequeños. Colocarlos en esas seis coordenadas cubre toda la plataforma. El mínimo es exactamente seis unidades, **192 bytes**.
2. **Demostrar la cantidad de tiles.** Con esos 192 bytes podemos poner un 16×16 en `(0,0)` y dos 8×8 en `(16,0)` y `(16,8)`. Son **tres tiles**. Dos grandes costarían 256 bytes. Un grande y un pequeño alcanzarían como máximo cinco de las seis marcas. Por eso tres es el óptimo entre las soluciones de 192 bytes.
3. **Por qué hay que reconsiderar las posiciones.** Otra solución de seis tiles usa columnas en X = **0, 6 y 12**, en ambas filas. Cubren de 0 a 19 sin huecos, pero ningún par está separado por los ocho píxeles necesarios para formar cuadrantes alineados. Una agrupación por cuadrantes exactos devolvería seis tiles. Reubicar los tiles permite encontrar la solución de tres del paso anterior.
4. **Cambiar el cupo cambia el óptimo.** Con máximo **un 8×8**, 192 bytes ya no son alcanzables: seis unidades solo admiten seis pequeños o un grande y dos pequeños. Con un grande y un pequeño tampoco se cubren las seis marcas. Dos grandes en `(0,0)` y `(2,0)` sí cubren toda la pose. Resultado exacto con ese cupo: **256 bytes y dos tiles**.

En **EyeRock 29**, los 2.816 bytes de la cobertura medida equivalen a 88 unidades. Si la primera fase encontrase una cobertura de 85 unidades, esa cobertura completa ya bajaría el techo a 2.720 bytes. Solo al descartar 84 unidades o menos quedaría demostrada la VRAM mínima. Después habría que demostrar el menor número de tiles para esas 85 unidades. **85 es un ejemplo hipotético**; la medición existente no establece ese valor.

## Cómo representar una pose

- Una variable binaria por cada colocación legal que cubra algún píxel opaco. Para cada píxel, la suma de las variables que lo cubren debe ser al menos uno. Esto permite solapamientos. Generar los candidatos en coordenadas locales y conservar el origen para reconstruir los tiles.
- Dos expresiones enteras: `U = pequeños + 4 × grandes` para VRAM y `T = pequeños + grandes` para cantidad. Aplicar `U ≤ 4 × maxBlocks` y el cupo configurado. En la fase mixta se puede expresar el orden exacto minimizando `(Tmax + 1) × U + T`, con una cota válida para `Tmax`, por ejemplo el número de colocaciones candidatas. Usar enteros de 64 bits y comprobar el rango.
- Eliminar posiciones del mismo tamaño con idéntica cobertura opaca y conservar una representante. Dos píxeles con la misma lista de colocaciones también pueden compartir restricción. Una restricción con una única colocación obliga a elegirla. Así una esquina o un píxel aislado puede condicionar la búsqueda desde cualquier parte del sprite.
- Guardar la mejor cobertura por el par `(U, T)`. Una sugerencia inicial al solver ayuda a buscar, pero el ripper retiene además su propia copia. Si el plazo vence entre fases, puede conocer la VRAM óptima y seguir teniendo pendiente el desempate. Solo declarar óptimo global al certificar ambos objetivos. Si ninguna cobertura encontrada cabe, distinguir plazo agotado de imposibilidad demostrada.

## Prueba y decisión

1. Comparar **A* actual**, **CP-SAT mixto directo** y **CP-SAT en dos pasos** con cupo ilimitado. Con cupo cuatro, comparar A* y CP-SAT mixto. Esto permite distinguir la ganancia del modelo de la ganancia de separar los objetivos.
2. Medir las poses 4, 12 y 29 de EyeRock con plazos de 1 y 5 segundos. Usar las mismas máscaras, capacidad, compilación Release y un hilo por implementación. Incluir construcción del modelo en el tiempo. Repetir tras el calentamiento y registrar mediana, tiempo hasta la primera cobertura, mejor par `(bytes, tiles)`, cota demostrada y tiempo hasta certificar ambos objetivos.
3. Verificar cada cobertura contra los píxeles originales, el cupo y el costo exportado. Contrastar con enumeración independiente en máscaras pequeñas y comprobar Klobber como control de poses rápidas. No cambiar las pruebas existentes.
4. Como criterio propuesto de mejora sustancial, buscar al menos **3× menos tiempo hasta el óptimo** en la mediana de los casos difíciles que ambas versiones certifiquen. Si el A* agota el plazo y el candidato certifica, informar ese resultado por separado. Si ambos agotan el plazo, comparar cobertura y cota. Adoptar el cambio solo si la ventaja justifica la dependencia nativa y se conserva la rapidez en las poses pequeñas.

La reducción a tiles de 8×8 con cupo ilimitado es exacta. La velocidad del solver en estas poses queda por medir. [Documentación de CP-SAT](https://developers.google.com/optimization/cp/cp_solver) · [Cobertura de puntos con cuadrados, Dániel Marx](https://www.cs.bme.hu/~dmarx/papers/marx-esa2005-slides.pdf)
