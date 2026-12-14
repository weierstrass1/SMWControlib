# Librería gráfica standalone de Dyxen

Instala `DyxenGraphics.asm` una vez en `PIXI/asm/ExtraDefines`. Carga también los defines de las tablas misc de tu instalación. Instala la carpeta `ASM/Routines/Dyxen` en `PIXI/routines`. PIXI compone el nombre de llamada con la carpeta y el archivo. Configura dos bytes de FreeRAM distintos y una lista ascendente de offsets OAM auditados en `DyxenOamConfig.asm`, junto a la librería en `PIXI/asm/ExtraDefines`. El ASM de cada sprite incluye sus datos y llama a su macro de dibujo.

## Parámetros y tablas

```asm
%DyxenDrawNormal(10, "s", "s", "s", "s", "s", "s", "n")
```

Los argumentos son conteo, tile code, atributos, tamaño, offset X, offset Y, offset X volteado y offset Y volteado. Un número fija el campo al ensamblar. `"s"` selecciona su tabla. `"n"` deshabilita el volteo del eje y solo se usa en los dos últimos argumentos. Los tamaños OAM son `0` para 8×8 y `2` para 16×16.

| Tabla | Contenido |
|---|---|
| `PoseStarts` | Una palabra por pose con el índice del primer tile. Se omite si todas las poses tienen un tile. |
| `PoseTileCounts` | Un byte por pose si el conteo varía. |
| `Tiles`, `Properties`, `Sizes` | Un byte por tile cuando su campo varía en el sprite. |
| `XOffset`, `YOffset` | Offsets sin volteo, como bytes con signo, cuando varían. |
| `XOffsetFlip`, `YOffsetFlip` | Offsets reflejados de cada eje, si se admite ese volteo y sus valores varían. Se calculan con `2 × pivote − offset − tamaño`. |

Todos los campos por tile comparten el mismo índice. El volteo selecciona otro conjunto de offsets y aplica XOR a los bits 6/7 de los atributos. Las tablas de tiles, tamaños y atributos se comparten entre orientaciones.

## Estado del sprite

`!Started` marca la inicialización de Cluster y Extended. El spawner lo limpia antes de activar un slot. Normal usa su entrada `INIT`.

`!FlipState` guarda el volteo global en los bits 2/3 y el volteo local de la animación en los bits 4/5. El selector desplaza el local dos posiciones y aplica XOR con el global. Antes ambos estados compartían el byte de `!Started` para ahorrar RAM. Ahora el volteo tiene su propia tabla, `!SpriteMiscTable1` en Normal y `!ClusterMiscTable6` o `!ExtendedMiscTable6` en las otras familias. El ASM no reserva ese alias si se desactivan ambos ejes. Al usar Extended con volteo, su tabla misc 6 debe existir y estar libre en la instalación.

## Macros públicas

| Macro | Flujo |
|---|---|
| `DyxenDrawNormal` | Calcula el origen completo, conserva los flags de pantalla del sprite y dibuja los tiles visibles en `$0300`. |
| `DyxenDrawCluster` | Lee las coordenadas de Cluster, resta la cámara y dibuja en `$0200`. |
| `DyxenDrawExtended` | Usa las coordenadas de Extended y el mismo camino de `$0200`. |

El llamador entra con A/X/Y de 8 bits, X en el slot del sprite y el banco de datos del sprite activo. El cuerpo conserva X y vuelve con A e índices de 8 bits. A, Y, flags y el scratch de dibujo se pueden modificar. Las tres familias validan cada tile con su coordenada completa antes de escribir OAM.

## Macros internas

| Macro | Responsabilidad |
|---|---|
| `DyxenScreenPosition` | Combina coordenadas alta y baja y resta la cámara. Guarda el origen como palabra en `$00/$02`. |
| `DyxenSelectDraw` | Decide qué ejes se voltean y expande el cuerpo con las tablas de offset y la máscara apropiadas. |
| `DyxenDrawTiles` | Carga inicio y conteo cuando hacen falta. Emite dibujo directo si todas las poses tienen un solo tile. En varias entradas, avanza el índice de datos y usa un contador. |
| `DyxenRestoreDrawX` | Vuelve a índices de 8 bits cuando el cuerpo cambió el ancho y recupera el slot apilado. |
| `DyxenConstantOffset` | Suma un offset constante al origen una vez antes de dibujar. Si es cero, omite la suma. |
| `DyxenWriteOamTile` | Escribe las coordenadas, tile y atributos en la página elegida. Calcula el índice de tamaño y X alta con A de 16 bits. |
| `DyxenLoadTileField` | Carga un inmediato o un byte de tabla según el parámetro. |
| `DyxenProperties` | Combina los atributos del tile con el volteo efectivo y las propiedades de SMW en `$64`. |
| `DyxenTileCoordinate` | Calcula una coordenada de pantalla de 16 bits para que la valide la rutina de Cluster/Extended. |

## Rutinas compartidas de PIXI

- `DyxenNormalScreenFlags` actualiza los flags de pantalla de Normal sin usar el origen para abortar el dibujo.

- `DyxenValidateTile200` recibe X/Y de pantalla en `$04/$08` y tamaño en `$0F`. Devuelve Carry si el tile intersecta el área de pantalla. Considera el tamaño al recortar por arriba o izquierda. Conserva X, Y y las coordenadas. La versión actual comprueba ambos ejes por tile.
- `DyxenResetOam200` se llama desde Start de Cluster y Extended. Guarda `$13` y pone el cursor en cero con cuatro instrucciones.
- `DyxenFindOam200` busca una entrada y devuelve su offset en Y con Carry activo. Si cambia `$13`, usa la misma macro de reinicio. Si agota la tabla, intenta el tramo anterior una vez. El llamador escribe la entrada enseguida. La tabla debe reservar offsets que otros dibujadores no escriban después.

Normal revisa que su escritura no sobrepase el final de la página `$0300`. La configuración de memoria de sprites del nivel determina el presupuesto real del slot. Cluster y Extended dejan los tiles que ya lograron dibujar si se agota la tabla. La tabla de producción de `$0200`, el recorte y la convivencia con otros sistemas requieren prueba en ROM.
