# Propuesta de gráficos standalone para Dyxen

Standalone exporta sprites estáticos. Dyxen analiza todas sus poses y genera un cuerpo de dibujo por sprite. La idea de Dynamic Xtreme es separar la selección de variante del bucle. Su macro `GraphicRoutine` recibe flags de campos constantes y ejes de volteo, y expande `GRSection` con las tablas que necesita. Dyxen aplicaría ese análisis al sprite entero. [DrawingSystem.asm](<D:/Users/pndia/Documents/GitHub/Dynamic-X/DynamicXtremeLibrary/Patch/Features/Implementation/DrawingSystem.asm:251>)

## Normal con un tile

Antes, la propuesta calculaba coordenadas de 16 bits, recortaba y escribía los bits altos por tile dentro del bucle. Esta es la variante que debe salir para un barril de un tile por pose, posición relativa cero, atributos base `$00`, tamaño 16×16 y únicamente tile code variable.

```asm
Draw:
    %GetDrawInfo()

    PHX
    LDA !PoseIndex,x
    TAX

    LDA $00
    STA $0300|!addr,y
    LDA $01
    STA $0301|!addr,y
    LDA BarrelTiles,x
    STA $0302|!addr,y
    LDA $64
    STA $0303|!addr,y

    PLX
    LDA #$00
    LDY #$02
    %FinishOAMWrite()
RTS

BarrelTiles:
    db $80,$82,$84
```

`GetDrawInfo` va al principio, antes de apilar X. La versión local puede salir de `Draw` si el sprite está fuera de pantalla. Deja Y con el índice OAM del slot y `$00/$01` con la posición. `FinishOAMWrite` recibe A = tiles escritos menos uno y Y = tamaño. Resuelve los bits altos y el recorte con el contrato de PIXI. [GetDrawInfo](<D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/routines/GetDrawInfo.asm>) · [FinishOAMWrite](<D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/routines/FinishOAMWrite.asm>)

## Qué se especializa al exportar

| Si todas las poses tienen… | El ASM generado… |
|---|---|
| Un tile | Dibuja una vez. La pose indexa los campos variables directamente. A = `$00` para FinishOAMWrite. |
| El mismo conteo de varios tiles | Usa un conteo inmediato y omite la tabla de conteos. Con un conteo potencia de dos puede calcular el inicio con shifts. |
| Conteo variable | Lee inicio y conteo una vez por pose. Sale antes de escribir si el conteo es cero. |
| X o Y relativo cero | Carga el origen de pantalla y lo escribe. Omite la suma y la tabla para ese eje. |
| X o Y relativo constante no cero | Suma el inmediato una vez antes del bucle. |
| Un único tile code | Escribe el inmediato. Solo lee una tabla si cambia. |
| Propiedad base `$00` | Carga `$64` directamente. Si el sprite voltea, agrega solo la máscara de flip solicitada. |
| Propiedad base constante no cero | Combina el inmediato con `$64` y la máscara de flip una vez antes del bucle. |
| Propiedad variable | Lee la tabla por tile y combina prioridad y flip. |
| Tamaño 16×16 fijo | Y = `$02` para FinishOAMWrite. El bucle omite completamente tamaños. |
| Tamaño 8×8 fijo | Y = `$00`. Mismo cuerpo que para 16×16. |
| Tamaños mixtos | Escribe el tamaño por entrada y finaliza con Y = `$FF`. |
| Un eje que nunca se voltea | Omite sus offsets reflejados y su selección de variante. |

El análisis compara los bytes reales. Por ejemplo, `$00` y `$02` en atributos significan dos valores distintos. Un valor constante de cero es una especialización propia porque ahorra incluso el `ORA` inmediato. El volteo se resuelve una vez por llamada y los offsets se calculan al exportar con `2 × pivote − offset − tamaño`.

## Código de la macro para varios tiles

Así se arma una variante Normal con conteo e inicio por pose, hasta 256 entradas en las tablas de tiles. Los parámetros de ejemplo son `tile=$80` o `-1` para tabla, `props=$00` o `-1` para tabla y `size=$00/$02`. Este cuerpo muestra X variable y Y constante para que se vea exactamente qué código se emite por cada campo. Para tablas mayores se conservan índices de 16 bits durante el bucle y se restauran a 8 antes de FinishOAMWrite.

```asm
macro DyxenNormalTileLoop(data, tile, props, size)
    %GetDrawInfo()

    PHX
    LDA !PoseIndex,x
    TAX
    LDA <data>_Counts,x
    BNE +
    PLX
    BRA ?Done
+
    DEC A
    STA $02                   ; Entrada A de FinishOAMWrite
    STA $03                   ; Contador del bucle
    LDA <data>_Starts,x
    TAX

if <props> > 0
    LDA $64
    ORA.b #<props>
    STA $04
endif

?Loop:
    LDA $00
    CLC
    ADC <data>_X,x
    STA $0300|!addr,y
    LDA $01
    STA $0301|!addr,y

if <tile> == -1
    LDA <data>_Tiles,x
else
    LDA.b #<tile>
endif
    STA $0302|!addr,y

if <props> == -1
    LDA <data>_Props,x
    ORA $64
elseif <props> == 0
    LDA $64
else
    LDA $04
endif
    STA $0303|!addr,y

    INX
    INY #4
    DEC $03
    BPL ?Loop

    PLX
    LDA $02
    LDY.b #<size>
    %FinishOAMWrite()
?Done:
endmacro
```

En tamaños mixtos, el bucle mantiene el índice de tamaños OAM en scratch. Se prepara una vez con el Y inicial dividido por cuatro. Este es el bloque adicional, antes de avanzar al siguiente tile. Se restaura el X que indexa los datos. La llamada final usa `LDY #$FF`.

```asm
    LDA Tiles_Sizes,x
    PHX
    LDX $05
    STA $0460|!addr,x
    PLX
    INC $05
```

Si el sprite usa volteo, el punto de entrada prepara la máscara una vez y selecciona las tablas de offsets antes del bucle. El caso de atributos constantes agrega esa máscara al valor preparado. El caso variable la combina después de leer los atributos de cada tile. El sprite sin volteos carece de estas operaciones.

## Cluster y Extended

Estos tipos tienen sus propias rutinas PIXI de coordenadas. Las revisadas son para un tile y tienen efectos sobre sprites fuera de pantalla. La de Extended usa una tabla vanilla de OAM y devuelve X/Y vis. en `$01/$02`. La de Cluster deja X/Y baja en `$00/$01`, X alta en `$02` y disponibilidad en Carry. [Extended GetDrawInfo](<D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/routines/Extended/GetDrawInfo.asm>) · [Cluster GetDrawInfo](<D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/routines/Cluster/GetDrawInfo.asm>)

Para varias entradas de `$0200`, separar la preparación de coordenadas de la reserva. La preparación devuelve origen de pantalla sin borrar la instancia por quedar su origen fuera del área visible. Un hijo grande todavía puede tener tiles visibles. El asignador común entrega los offsets de una tabla auditada. El cuerpo especializado escribe X/Y/tile/atributos en `$0200`. Cada escritura visible actualiza el espejo de tamaño/X alta en `$0420` usando el índice de la entrada. `FinishOAMWrite` de Normal referencia `$0300` y sus tablas de slot, así que el finalizador de `$0200` tiene que ser propio. Para tamaños fijos, su valor se combina con X alta sin cargar tabla.

La propuesta anterior adelantaba un asignador sin mapa validado. Aquí el requisito para cerrar el código de Cluster y Extended es identificar las entradas vanilla y sus condiciones de uso, e incluir PIXI y la configuración de ROM objetivo. El banco `$02` ya tiene una ruta de Extended que utiliza `$90,$94,…,$AC`. Una entrada oculta todavía puede tener otro dueño en el mismo frame. [Tabla vanilla de Extended](https://github.com/IsoFrieze/SMWDisX/blob/master/bank_02.asm#L4225-L4226)

## Validación

Ensamblar la variante Normal de un tile y las variantes uniformes y mixtas con las rutinas reales de PIXI. Comparar el ASM expandido para verificar que los campos constantes eliminan cargas, sumas y tablas. En ROM, revisar el presupuesto OAM de Normal y probar tiles parcialmente visibles. Para `$0200`, verificar coexistencia con efectos vanilla antes de fijar la tabla de reserva.

## Selección de código al ensamblar

El caso de un tile mostrado arriba tiene su propio cuerpo. La macro de entrada selecciona el cuerpo en Asar, antes de ejecutar el juego. El parámetro `oneTile` vale 1 únicamente si **cada pose tiene exactamente un tile**. Si hay una pose vacía se usa conteo por pose y se comprueba antes de reservar OAM. Si todos los campos son constantes, el cuerpo de un tile omite hasta la lectura de `!PoseIndex,x`.

```asm
macro DyxenDrawNormal(data, oneTile, tile, props, size)
if <oneTile>
    %DyxenNormalOneTile(<data>, <size>)
else
    %DyxenNormalTileLoop(<data>, <tile>, <props>, <size>)
endif
endmacro
```

Para una plataforma con todos los tiles en `YOffset = -4`, `GetDrawInfo` deja el origen en `$01`. El cuerpo prepara la altura **una vez**. Dentro del bucle solo la copia a OAM.

```asm
    LDA $01
    SEC
    SBC #$04
    STA $04

.Loop
    LDA $00
    CLC
    ADC PlatformX,x
    STA $0300|!addr,y
    LDA $04
    STA $0301|!addr,y

    ; Escribir tile y atributos, avanzar al siguiente tile.
```

Para X constante se aplica lo mismo con `$00`. Si el offset constante es 0, se usa directamente el origen. Si el sprite usa volteo sobre ese eje, Dyxen analiza por separado los offsets reflejados. Por ejemplo, con pivote Y=8 y offset Y=−4, un tile de 16×16 refleja su Y a 4, y uno de 8×8 a 12. Con tamaños uniformes sigue siendo una constante por variante. Con tamaños mixtos, Y reflejada necesita datos por tile aunque Y original sea constante.

## Código concreto para Cluster y Extended

Los dos tipos comparten el escritor de `$0200` y la reserva. Lo que cambia es de qué tablas se leen las coordenadas. Este ejemplo cubre una instancia de **un tile de 16×16**, offset cero en ambos ejes, atributo base cero y tile code que cambia por pose. También muestra el caso de un tile sin bucle en estas familias.

```asm
; Se elige en el ASM exportado según la familia.
; Cluster:
Draw:
    %DyxenOneTile200("!ClusterXLow,x", "!ClusterXHigh,x", "!ClusterYLow,x", "!ClusterYHigh,x", SpriteTiles, $02)
RTS

; El Extended genera el mismo Draw con estos argumentos:
; %DyxenOneTile200("!ExtendedXLow,x", "!ExtendedXHigh,x", "!ExtendedYLow,x", "!ExtendedYHigh,x", SpriteTiles, $02)
```

La macro recibe el slot en X e índices de 8 bits. Aquí `SpriteTiles` tiene un byte por pose. El asignador conserva X y devuelve en Y el offset OAM del slot libre. La rutina calcula posición de pantalla completa únicamente para determinar los bits altos de X y si el tile es elegible. Un tile visible no usa el finalizador de Normal.

```asm
macro DyxenOneTile200(xl, xh, yl, yh, tiles, size)
    LDA <xh>
    XBA
    LDA <xl>
    REP #$20
    SEC
    SBC $1A
    CMP.w #$0100
    BCC +
    CMP.w #$FFF9-((<size>&2)*4)
    BCS +
    SEP #$20
    JMP ?Done
+
+
    STA $00
    SEP #$20

    LDA <yh>
    XBA
    LDA <yl>
    REP #$20
    SEC
    SBC $1C
    CMP.w #$00E0
    BCC +
    CMP.w #$FFF9-((<size>&2)*4)
    BCS +
    SEP #$20
    JMP ?Done
+
+
    STA $02
    SEP #$20

    JSL DyxenClaimOam200
    BCS +
    JMP ?Done
+

    LDA $00
    STA $0200|!addr,y
    LDA $02
    STA $0201|!addr,y

    PHX
    LDA !PoseIndex,x
    TAX
    LDA <tiles>,x
    PLX
    STA $0202|!addr,y
    LDA $64
    STA $0203|!addr,y

    TYA
    LSR #2
    TAY
    LDA $01
    AND #$01
if <size> != 0
    ORA.b #<size>
endif
    STA $0420|!addr,y
    BRA ?Done

?Done:
endmacro
```

Para varios tiles, calcular el origen una vez. La validación usa el offset y el tamaño de cada tile. Si queda fuera de pantalla, se continúa con el siguiente. Si queda visible, se pide un slot y se escribe inmediatamente. Cuando se agota el OAM, se termina el dibujo y quedan los tiles que ya se escribieron.

### Cursor compartido sin hijack

La propuesta anterior reservaba toda la pose con una llamada y dependía de un hook para reiniciar el cursor.

```asm
    LDA TileCount
    JSL DyxenReserveOam200
    BCC .Return
```

El reemplazo pide una entrada por tile visible. La tabla empieza por el slot de mayor offset que la auditoría confirme como exclusivo para Dyxen durante toda la pasada de dibujo. Ese primer slot sirve de marca. `!DyxenOamCursor` es un único byte compartido por Cluster y Extended. El cursor indica el siguiente índice de la tabla que se debe revisar.

```asm
; Entrada con A, X e Y de 8 bits. Conserva X y los scratch del tile.
; Carry set: Y contiene un offset de OAM $0200, listo para escribir.
DyxenClaimOam200:
    LDA.l $7E0201+!DyxenOamMarker
    CMP.b #!DyxenOamHiddenY
    BNE +
    LDA #$00
    STA !DyxenOamCursor
+
    PHX
    LDX !DyxenOamCursor
.Scan
    CPX.b #!DyxenOamSlotCount
    BCS .Full
    LDA.l DyxenOam200Slots,x
    TAY
    INX
    STX !DyxenOamCursor
    TYA
    TAX
    LDA.l $7E0201,x
    CMP.b #!DyxenOamHiddenY
    BNE .Occupied

    PLX
    SEC
RTL

.Occupied
    LDX !DyxenOamCursor
    BRA .Scan

.Full
    PLX
    CLC
RTL
```

La dirección long de ejemplo corresponde al espejo OAM de LoROM. La librería debe definir la dirección con el mapeo de PIXI para cada plataforma, incluidos los remaps SA-1. El llamador escribe inmediatamente los cuatro bytes OAM y el dato de tamaño/X alta. Si la Y que se va a escribir coincide con el valor de ocultación, el tile no puede servir como marca. Primero se aplica el recorte y se confirma una Y visible que distinga la escritura del borrado.

**Ejemplo.** Si la auditoría confirma `$FC`, la marca se lee en la Y de esa entrada, `$02FD`. Tras la limpieza vanilla está oculta. El primer tile visible reinicia el cursor y ocupa `$FC`. El siguiente tile ve la marca visible y empieza en la segunda entrada. Si no se dibuja durante varios frames, la marca sigue oculta y el próximo escritor reinicia el cursor.

### Verificación antes de fijar la tabla

Comprobar en SMW y PIXI el valor de ocultación, el momento de la limpieza y qué procesos pueden escribir el slot elegido. Probar Cluster y Extended consecutivos, un frame sin tiles, varios frames sin llamadas y el agotamiento de la tabla. `$FC` es un candidato de ejemplo. El offset de producción se fija con la auditoría.
