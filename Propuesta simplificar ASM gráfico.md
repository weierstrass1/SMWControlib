# Propuesta para simplificar el ASM gráfico de Dyxen

Separar el dibujo de una pieza del recorrido de una pose y reducir los cambios de ancho dentro del dibujo. Se conservan las tres macros públicas y la geometría de salida comprobada por Mesen.

## 1. Seleccionar un tile o varios al ensamblar

En [DyxenGraphics.asm](ASM/ExtraDefines/DyxenGraphics.asm), `DyxenDrawTiles` repite la condición de un tile al preparar datos, escribir y avanzar.

Antes, estos fragmentos están en la misma macro:

```asm
if not(stringsequal("<count>", "1"))
    ; Cargar conteo e índice inicial.
endif

; ... preparar y escribir el tile ...

if not(stringsequal("<count>", "1"))
    INX
    DEC $07
    BMI +
    JMP ?.Tile
+
endif
```

Después, Asar elige la ruta una vez:

```asm
macro DyxenDrawTiles(page, count, tile, prop, size, px, py, xt, yt, flip)
if stringsequal("<count>", "1")
    %DyxenDrawOneTile(<page>, <tile>, <prop>, <size>, <px>, <py>, <xt>, <yt>, <flip>)
else
    %DyxenDrawPose(<page>, <count>, <tile>, <prop>, <size>, <px>, <py>, <xt>, <yt>, <flip>)
endif
endmacro
```

`DyxenDrawOneTile` carga `!PoseIndex,x` solo si algún campo viene de tabla. Para un Normal con todo fijo, X sigue siendo el slot del sprite y no se emite `PHX`, contador ni bucle. En la otra ruta, se lee el conteo, se descarta una pose vacía y se obtiene el inicio desde `PoseStarts`. Las dos rutas reutilizan la preparación de tamaño, coordenadas y atributos.

El bucle multi-tile queda así. Los dos bloques de escritura se seleccionan en Asar. Carry del escritor de `$0200` indica si se obtuvo una entrada.

```asm
?.Tile
    %DyxenPrepareTile(<size>, <px>, <py>, <xt>, <yt>)
    BCC ?.Next

if <page> == 0
    PHY
    %DyxenWriteOamTile($0300, $0460, <tile>, <prop>, <flip>)
    PLY
    INY #4
else
    %DyxenWriteAvailableOam200(<tile>, <prop>, <flip>)
    BCC ?.Restore
endif

?.Next
    INX
    DEC $07
    BEQ ?.Restore
    JMP ?.Tile

?.Restore
    SEP #$10
    PLX
```

`DyxenWriteAvailableOam200` concentra las operaciones que solo necesita esa página. Preserva X de 16 bits, ajusta los índices para el asignador y deja intacto su Carry en el retorno.

```asm
macro DyxenWriteAvailableOam200(tile, prop, flip)
?Write:
    PHX
    SEP #$10
    %DyxenFindOam200()
    REP #$10
    PLX
    BCC ?.Done

    %DyxenWriteOamTile($0200, $0420, <tile>, <prop>, <flip>)
    SEC
?.Done
endmacro
```

Ejemplo: de tres tiles Normal, el primero queda fuera de pantalla. El bucle consume tres datos, pero solo avanza dos veces en OAM. Una pose vacía no escribe ninguna entrada.

## 2. Usar el conteo real

[DyxenGraphics.asm](ASM/ExtraDefines/DyxenGraphics.asm) hoy guarda `conteo − 1` y termina cuando el contador pasa a negativo. Después se guarda el conteo real en `$07`. El bucle termina con `BEQ`, como se muestra arriba. La comprobación de fin de página de Normal sigue usando el último offset incluido:

```asm
    STA $07

    ; Después de resolver el índice inicial de datos:
    REP #$20
    LDA $07
    AND.w #$00FF
    DEC A
    ASL #2
    STA $0A
    TYA
    CLC
    ADC $0A
    CMP.w #$0100
    SEP #$20
    BCC +
    JMP ?.Restore
+
```

Con tres tiles y Y=`$F4`, el último slot está en `$FC`. El límite de 64 tiles por pose que aplica el exportador se conserva.

## 3. Calcular X e Y con A de 16 bits

Antes, cada llamada a `DyxenTileCoordinate` cambia el ancho a 16 bits y vuelve a 8. Después, `DyxenPrepareTile` agrupa las dos coordenadas:

```asm
macro DyxenPrepareTile(size, px, py, xt, yt)
    %DyxenLoadTileField(<size>, Sizes)
    STA $0F

    REP #$20
    %DyxenTileCoordinate(<px>, $00, <xt>, $04)
    %DyxenTileCoordinate(<py>, $02, <yt>, $08)
    SEP #$20

    %DyxenValidateTile200()
endmacro
```

`DyxenTileCoordinate` recibe y devuelve A de 16 bits. Se quitan su `REP` y su `SEP` internos. Guarda la posición en el mismo scratch y el validador sigue recibiendo A de 8 bits. Se ahorran seis ciclos por tile al eliminar un `SEP` y un `REP`.

## 4. Escoger el límite de recorte antes de guardar

En [DyxenValidateTile200.asm](ASM/Routines/DyxenValidateTile200.asm), la versión actual guarda −7 y lo sobrescribe con −15 si el tile es de 16×16.

Antes:

```asm
    REP #$20
    LDA.w #$FFF9
    STA $0A
    LDA $0F
    AND.w #$0002
    BEQ +
    LDA.w #$FFF1
    STA $0A
+
```

Después:

```asm
    LDA $0F
    REP #$20
    BEQ ?.Small
    LDA.w #$FFF1
    BRA ?.SetLimit
?.Small
    LDA.w #$FFF9
?.SetLimit
    STA $0A
```

El contrato de entrada admite `$00` o `$02`. `REP` conserva el flag Z que dejó la lectura de tamaño. Para un tile de 8×8, Y=−7 aún muestra un píxel y Y=−8 ya no se dibuja. Para uno de 16×16, el corte equivalente está entre −15 y −16.

## Verificación

- Ejecutar la suite original en Mesen y verificar que sus archivos conservan sus hashes.
- Comparar el ASM ensamblado para un tile fijo, uno con tablas y una pose de conteo variable. Revisar también el camino de pose vacía y el de OAM agotado.
- Contar ciclos y bytes de las rutas representativas. Los seis ciclos de los cambios de ancho son un ahorro estático. El costo total por sprite se comprueba con las instrucciones emitidas.
