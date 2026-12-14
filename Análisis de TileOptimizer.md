# Cómo busca TileOptimizer y dónde reducir trabajo

Dyxen le pide cubrir los píxeles opacos de una pose con tiles de 8×8 y 16×16. Un tile puede contener transparencia y solaparse con otro. Elegir el tile que más cubre en este momento puede dejar píxeles aislados que obliguen a usar más tiles después. Por eso el algoritmo explora varias colocaciones.

## Recorrido de una pose

1. `OptimizerProcessor` construye una máscara con los píxeles de alfa 255 y calcula sus límites. Para cada píxel pendiente que examina, estima cuántas colocaciones candidatas tiene de cada tamaño. `GetBestOption` escoge un píxel con pocas opciones para reducir las ramas que se abren.
2. `TileOptimizer.Optimize` mantiene las alternativas en una cola de prioridad. Cada `Node` representa una colocación parcial. Su prioridad principal es **tiles ya usados + redondeo hacia arriba de (píxeles pendientes / 256)**. Ese segundo término es el mínimo teórico por área para tiles de hasta 16×16. En empates compara primero el área total de los tiles usados más el área pendiente, y luego las heurísticas restantes.
3. Al expandir un nodo reconstruye la máscara pendiente, escoge el siguiente píxel y genera hijos. Si ya agotó el límite de tiles pequeños, solo genera hijos grandes. Devuelve la primera cobertura completa que extrae de la cola. Esta descripción explica cómo ordena sus candidatos. Demostrar un óptimo global exigiría verificar también qué colocaciones excluye `GetOptions`.
4. Después de la búsqueda, Dyxen llama a `Reduce16x16Tiles`. Esta fase puede reemplazar un tile grande por uno o dos pequeños según los píxeles presentes. Conviene medir por separado el resultado de la búsqueda y el que termina exportándose.

## Qué comprobé

Probé la DLL Debug desde PowerShell con imágenes sintéticas de 32×32 y el límite de tiles pequeños por defecto de la biblioteca. Mediana de 21 llamadas a `Optimize` por caso tras un calentamiento. Los tiempos incluyen la llamada desde PowerShell.

| Contenido opaco | Tiles devueltos antes de la reducción | Tiempo |
|---|---|---:|
| Un cuadrado de 16×16 | 1 grande | 0,39 ms |
| Cuatro cuadrados de 8×8, uno por esquina | 4 pequeños | 0,48 ms |
| Imagen completamente opaca | 4 grandes | 0,36 ms |
| Imagen transparente | Lanza `NullReferenceException` | — |

El caso de las esquinas explica una limitación de la heurística. Quedan 256 píxeles, así que la estimación inicial es **1 tile**. Sin embargo, ningún tile de 16×16 alcanza dos esquinas y hacen falta **4**. En una pose dispersa, muchas rutas pueden parecer igualmente prometedoras. Estos ejemplos muestran el comportamiento, pero todavía falta perfilar poses lentas reales para atribuir el tiempo de espera.

## Prioridad para ganar velocidad: reconocer antes las ramas que pueden ganar

Probé una cota geométrica en una copia temporal del código de búsqueda. Antes de empezar, se recorre la máscara y se seleccionan píxeles opacos de modo que, para cada pareja, la distancia en X o en Y sea de al menos 16 píxeles. Ningún tile admitido puede cubrir dos puntos seleccionados. Si quedan siete sin cubrir, hacen falta al menos siete tiles más. El conjunto puede ser voraz: cualquier conjunto que respete esa separación da una cota válida.

Antes, en el cálculo de prioridad de cada nodo:

```csharp
Heuristic = (int)Math.Ceiling(remainingArea / maxArea);
```

Después, con el número de puntos seleccionados que siguen pendientes:

```csharp
int areaBound = (int)Math.Ceiling(remainingArea / maxArea);
Heuristic = Math.Max(areaBound, remainingWitnesses);
```

El hijo hereda el contador del padre y resta uno si su tile cubre un punto seleccionado que seguía pendiente. La máscara del padre permite comprobarlo incluso cuando los tiles se solapan. Se conservan los candidatos, el límite de tiles pequeños y los desempates originales.

### Resultado en tres poses sintéticas

Cada pose mide 64×64 y contiene nueve cuadrados opacos de 8×8 en una cuadrícula de 3×3. Solo varía la distancia entre sus orígenes. Compilé las mismas fuentes con optimizaciones y alterné ambas prioridades. Los tiempos son medianas de 11 ejecuciones por variante tras un calentamiento, e incluyen preparar los puntos mediante un recorrido adicional del bitmap.

| Distancia | Nodos expandidos, actual → nueva | Mediana actual → nueva |
|---|---:|---:|
| 13 px | 255 → 8 | 3,30 → 2,61 ms |
| 18 px | 255 → 8 | 3,17 → 2,50 ms |
| 24 px | 255 → 8 | 4,10 → 2,50 ms |

Las seis búsquedas terminaron con nueve tiles de 8×8. En estos casos podemos demostrar que es óptimo: hay nueve puntos incompatibles entre sí y la solución los cubre con nueve tiles del menor tamaño disponible. La cota descarta **por prioridad** muchas ramas antes de llegar a la primera solución completa. El prototipo conserva esas ramas en la cola.

**Decisión propuesta.** Probar primero esta cota en poses reales lentas, incluyendo siluetas densas e irregulares. Reutilizar la máscara de opacidad que Dyxen ya construye para evitar el segundo recorrido con `GetPixel`. Medir tiempo total y expansiones: en una pose compacta la cota de área puede ser igual de fuerte y el cálculo adicional puede costar más de lo que ahorra.

## Mejora secundaria para memoria

**Eliminar las copias de la ruta y la retención de ramas.** Hoy cada hijo copia todos los tiles de su padre, conserva una referencia al padre y queda guardado en la lista de hijos. Mientras siga en la cola un descendiente, esa cadena puede mantener vivas ramas hermanas ya procesadas. Este coste crece con el tamaño del árbol y puede reducirse conservando las mismas prioridades y colocaciones.

Antes, en el constructor de un hijo de `Node`:

```csharp
Parent = p;
Content = new List<Tile>(p.Content) { t };
```

Después, esquema de la representación interna:

```csharp
Parent = p;
PlacedTile = t;
```

Al expandir, copiar la máscara base y marcar el tile de cada antecesor. Para marcar píxeles cubiertos, el orden es indiferente. Entregar cada hijo directamente a la cola y reconstruir la lista en orden original solo al encontrar la solución. Revisar consumidores de las propiedades públicas de `Node` antes de cambiarlas. Ejemplo: con 12 tiles colocados y 20 hijos, hoy se copian 240 referencias previas solo para construir esos hijos.

## Qué mediría después

- **Si domina la búsqueda de candidatos:** `GetOptions` recorre hasta 15×15 y 31×31 posiciones por píxel evaluado para obtener los extremos opacos. Probar una máscara por filas con bits para localizar esos mismos extremos. Comparar los rangos de candidatos con la versión actual, especialmente junto a bordes.
- **Si domina la cantidad de nodos:** probar una cota adicional basada en píxeles separados. Elegir píxeles pendientes tales que cada pareja difiera al menos 16 en X o en Y. Cada uno exige un tile distinto. Usar el máximo entre este conteo y la cota por área. En el ejemplo de las esquinas se puede obtener 4 desde el inicio. Medir si el ahorro de expansiones compensa calcular la cota.
- **Antes de comparar rendimiento:** definir la salida de una pose transparente. Actualmente la búsqueda obtiene opciones nulas y las desreferencia. En Dyxen también importa decidir si esa pose vacía conserva su índice de animación.

Para decidir con datos, compararía la versión actual y el primer cambio sobre las mismas poses difíciles, con idéntico límite de 8×8. Registraría tiempo, memoria asignada, nodos expandidos y máximo de nodos en cola. Verificaría la cobertura, el orden y las coordenadas de los tiles antes y después de la reducción. Así se distingue una búsqueda más barata de un cambio en el sprite exportado.
