# Propuesta del cursor OAM standalone

Cluster y Extended comparten dos bytes de FreeRAM, `!DyxenOamLastFrame` y `!DyxenOamCursor`. Se compara `$13` al pedir una entrada para un tile visible. Si cambió, se guarda el valor nuevo y se vuelve al índice 0 de la tabla. El índice 0 apunta al **offset OAM más bajo configurado**.

SMW incrementa `$13` en `$008070` antes de ejecutar el modo de juego. El slot marcador deja de ser necesario. [Desensamblado de SMW](<D:/Users/pndia/Documents/Download/SMWDisC_Date_2022_02_27/SMWDisC.txt:155>)

## Antes

En `backend/Logic/StandaloneGraphicsExport.cs`, `OamRoutine` mira la Y del primer slot para decidir si debe reiniciar el cursor.

```asm
?main:
    PHX
    LDA.l ?Slots
    TAX
    LDA.l $000201|!addr,x
    CMP #$F0
    BNE +
    LDA #$00
    STA.l !DyxenOamCursor
+
    LDA.l !DyxenOamCursor
    TAX
?.Scan
    CPX.b #(?SlotsEnd-?Slots)
    BCS ?.Full
    LDA.l ?Slots,x
    TAY
    INX
    TXA
    STA.l !DyxenOamCursor

    TYX
    LDA.l $000201|!addr,x
    CMP #$F0
    BNE +
    PLX
    SEC
RTL
+
    LDA.l !DyxenOamCursor
    TAX
    BRA ?.Scan

?.Full
    PLX
    CLC
RTL
```

## Después

Reemplazar el cuerpo de `OamRoutine` por este bloque. `Scan` recorre desde X hasta el final. Si la primera búsqueda falla y empezó después del índice cero, se revisa una vez el prefijo saltado. Así se recuperan entradas que estén libres tras el desbordamiento de `$13`, con un máximo de un examen por entrada en esa llamada.

```asm
; A/X/Y de 8 bits. Conserva X y el scratch del dibujador.
; Carry set: Y contiene el offset OAM de la entrada libre.
?main:
    PHX

    LDA $13
    CMP.l !DyxenOamLastFrame
    BEQ +
    STA.l !DyxenOamLastFrame
    LDA #$00
    STA.l !DyxenOamCursor
+
    LDA.l !DyxenOamCursor
    CMP.b #(?SlotsEnd-?Slots)
    BCC +
    LDA.b #(?SlotsEnd-?Slots)
+
    PHA                         ; Límite exclusivo del segundo tramo
    TAX
    LDA.b #(?SlotsEnd-?Slots)
    JSR ?.Scan
    BCS ?.Found

    PLA
    BEQ ?.Full
    PHA
    LDX #$00
    JSR ?.Scan
    BCC ?.DiscardLimit

?.Found
    PLA
    PLX
    SEC
RTL

?.DiscardLimit
    PLA
?.Full
    PLX
    CLC
RTL

; A = límite exclusivo, X = primer índice.
?.Scan
    PHA
?.Next
    TXA
    CMP $01,s
    BCS ?.Exhausted
    LDA.l ?Slots,x
    TAY
    PHX
    TYX
    LDA.l $000201|!addr,x
    CMP #$F0
    PLX
    BEQ ?.Free
    INX
    BRA ?.Next

?.Free
    INX
    TXA
    STA.l !DyxenOamCursor
    PLA
    SEC
RTS

?.Exhausted
    PLA
    CLC
RTS

?Slots:
    db !DyxenOamSlots
?SlotsEnd:
```

El llamador escribe la entrada inmediatamente al recibir Carry activo. Mantener la tabla sin duplicados y ordenarla en sentido **ascendente**. Por ejemplo, con offsets `$90,$98,$FC`, los tiles A, B y C se asignan en ese orden, igual que en la escritura ascendente de Normal en `$0300`. Los valores son ilustrativos. Cada hack configura sus offsets verificados.

Si hubo 256 frames sin llamadas y `$13` coincide, el reintento evita declarar el mapa lleno cuando quedaron slots libres antes del cursor. Si se obtiene un slot detrás del cursor guardado en esa primera llamada, esa pose podría empezar en un índice más alto que los tiles obtenidos tras el reintento. Para una pose que requiera conservar el orden aun en ese caso, ordenar las entradas elegidas antes de escribir sus tiles, o recorrer la tabla desde 0 al comenzar esa pose. El cursor por sí solo conserva el orden mientras el recorrido avanza sin vuelta.

El chequeo de Y oculta detecta entradas que otro dibujador ya escribió. La lista configurada sigue siendo responsable de evitar conflictos con escritores que se ejecuten después.

## Verificación

Ensamblar con Asar y probar dos pedidos el mismo frame, cambio de `$13`, wrap de `$FF` a `$00`, 256 frames sin llamadas y un slot ocupado entre dos libres. Comparar una pose con tiles superpuestos en `$0200` y `$0300` para verificar su orden relativo.
