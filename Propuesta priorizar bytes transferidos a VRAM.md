# Priorizar los bytes transferidos a VRAM

Elegir la cobertura completa que transfiera menos bytes a VRAM. Entre coberturas con los mismos bytes, elegir la que use menos tiles. El cupo de 8×8 y la reserva de VRAM siguen limitando qué coberturas caben.

## Antes y después

Hoy, `TileOptimizer.IsBetterVram` compara los bloques reservados. Si empatan, prioriza el menor número de tiles.

```csharp
long blocks = GraphicsBlocks(count, small);
long bestBlocks = GraphicsBlocks(bestCount, bestSmall);
return blocks < bestBlocks || (blocks == bestBlocks &&
    (count < bestCount || (count == bestCount && small > bestSmall)));
```

Cambiar la comparación para usar `GraphicsUnits`, donde cada unidad representa 32 bytes transferidos por el empaquetado actual.

```csharp
long units = GraphicsUnits(count, small);
long bestUnits = GraphicsUnits(bestCount, bestSmall);
return units < bestUnits || (units == bestUnits && count < bestCount);
```

En la pose 0 de EyeRock, dos 16×16 transfieren **256 bytes**. Un 16×16 y dos 8×8 transfieren **192 bytes**. Ambas coberturas reservan dos bloques, pero la segunda debe ganar si cubre todos los píxeles y el cupo admite dos pequeños.

## Aplicar el criterio en toda la búsqueda

- **Compactación y vencimiento.** Usar la nueva comparación para guardar mejoras desde la cobertura inicial. Si vence el plazo, devolver la cobertura válida guardada con menos bytes y, en empate, menos tiles.
- **Poda.** En `TileCoverSearch.Search`, comparar la cota de unidades directamente con el coste de la mejor cobertura. La cota suma las unidades ya colocadas y el redondeo hacia arriba de los píxeles pendientes divididos por 64. Si iguala el coste guardado, podar únicamente si la cota de cantidad tampoco permite mejorar el empate.
- **Capacidad.** Conservar la comprobación independiente de bloques reservados. Comparar el coste con la suma de los chunks que genera `GetDynamicSource`, multiplicada por 32.

## Verificación

1. Probar la pose 0 con cupo de al menos dos pequeños. Verificar cobertura y que la mezcla de un grande y dos pequeños gane frente a dos grandes. Registrar la mejor mezcla real y los bytes exportados.
2. Repetir con cupos de cero y uno. Comprobar que el optimizador respete ambos y verifique la capacidad.
3. Comparar con enumeración exhaustiva en máscaras pequeñas, incluyendo un empate por bytes con distinta cantidad de tiles. Forzar el vencimiento y comprobar que se conserve la mejor cobertura completa encontrada.
