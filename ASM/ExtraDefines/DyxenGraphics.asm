; Install once and include from PIXI's shared headers.
; A/X/Y are 8-bit at entry and exit. X is the sprite slot.
macro DyxenDrawNormal(count, tile, prop, size, px, py, fx, fy)
if not(stringsequal("<count>", "0"))
    %DyxenScreenPosition("!E4,x", "!14E0,x", $1A, $00)
    %DyxenScreenPosition("!D8,x", "!14D4,x", $1C, $02)
    %DyxenNormalScreenFlags()
    LDY !15EA,x
endif
    %DyxenSelectDraw(0, <count>, <tile>, <prop>, <size>, <px>, <py>, <fx>, <fy>)
endmacro

macro DyxenDrawCluster(count, tile, prop, size, px, py, fx, fy)
    %DyxenScreenPosition("!cluster_x_low,x", "!cluster_x_high,x", $1A, $00)
    %DyxenScreenPosition("!cluster_y_low,x", "!cluster_y_high,x", $1C, $02)
    %DyxenSelectDraw(1, <count>, <tile>, <prop>, <size>, <px>, <py>, <fx>, <fy>)
endmacro

macro DyxenDrawExtended(count, tile, prop, size, px, py, fx, fy)
    %DyxenScreenPosition("!extended_x_low,x", "!extended_x_high,x", $1A, $00)
    %DyxenScreenPosition("!extended_y_low,x", "!extended_y_high,x", $1C, $02)
    %DyxenSelectDraw(1, <count>, <tile>, <prop>, <size>, <px>, <py>, <fx>, <fy>)
endmacro

macro DyxenScreenPosition(low, high, camera, dest)
    LDA <high>
    XBA
    LDA <low>
    REP #$20
    SEC
    SBC <camera>
    STA <dest>
    SEP #$20
endmacro

; Position values are immediates. s selects the corresponding table.
; n in fx/fy means the axis cannot flip.
macro DyxenSelectDraw(page, count, tile, prop, size, px, py, fx, fy)
?Select:
if not(stringsequal("<count>", "0"))
if not(stringsequal("<fx>", "n")) || not(stringsequal("<fy>", "n"))
    ; XOR local flip (bits 4/5) with global flip (bits 2/3).
    LDA !FlipState,x
    LSR #2
    EOR !FlipState,x
if not(stringsequal("<fx>", "n")) && not(stringsequal("<fy>", "n"))
    AND #$0C
    BNE ?.HasFlip
    JMP ?.Normal
?.HasFlip
    CMP #$04
    BEQ ?.DrawFlipX
    JMP ?.CheckY
?.DrawFlipX
    %DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <fx>, <py>, XOffsetFlip, YOffset, $40)
    JMP ?.Done
?.CheckY
    CMP #$08
    BEQ ?.DrawFlipY
    JMP ?.FlipBoth
?.DrawFlipY
    %DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <px>, <fy>, XOffset, YOffsetFlip, $80)
    JMP ?.Done
?.FlipBoth
    %DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <fx>, <fy>, XOffsetFlip, YOffsetFlip, $C0)
    JMP ?.Done
elseif not(stringsequal("<fx>", "n"))
    AND #$04
    BNE ?.DrawFlipXOnly
    JMP ?.Normal
?.DrawFlipXOnly
    %DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <fx>, <py>, XOffsetFlip, YOffset, $40)
    JMP ?.Done
else
    AND #$08
    BNE ?.DrawFlipYOnly
    JMP ?.Normal
?.DrawFlipYOnly
    %DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <px>, <fy>, XOffset, YOffsetFlip, $80)
    JMP ?.Done
endif
endif
?.Normal
    %DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <px>, <py>, XOffset, YOffset, $00)
?.Done
endif
endmacro

macro DyxenDrawTiles(page, count, tile, prop, size, px, py, xt, yt, flip)
if stringsequal("<count>", "1")
    %DyxenDrawOneTile(<page>, <tile>, <prop>, <size>, <px>, <py>, <xt>, <yt>, <flip>)
else
    %DyxenDrawPose(<page>, <count>, <tile>, <prop>, <size>, <px>, <py>, <xt>, <yt>, <flip>)
endif
endmacro

macro DyxenDrawOneTile(page, tile, prop, size, px, py, xt, yt, flip)
?DrawOne:
if stringsequal("<tile>", "s") || stringsequal("<prop>", "s") || stringsequal("<size>", "s") || stringsequal("<px>", "s") || stringsequal("<py>", "s")
    LDA !PoseIndex,x
    PHX
    TAX
endif

    %DyxenPrepareDraw(<px>, <py>, <prop>, <flip>)
    %DyxenPrepareTile(<size>, <px>, <py>, <xt>, <yt>)
    BCC ?.Done
if <page> == 0
    %DyxenWriteOamTile($0300, $0460, <tile>, <prop>, <flip>)
else
    %DyxenWriteAvailableOam200(<tile>, <prop>, <flip>, 0)
endif
?.Done
if stringsequal("<tile>", "s") || stringsequal("<prop>", "s") || stringsequal("<size>", "s") || stringsequal("<px>", "s") || stringsequal("<py>", "s")
    PLX
endif
endmacro

macro DyxenDrawPose(page, count, tile, prop, size, px, py, xt, yt, flip)
?DrawPose:
    LDA !PoseIndex,x
    PHX
    REP #$30
    AND.w #$00FF
    TAX
    SEP #$20

if stringsequal("<count>", "s")
    LDA PoseTileCounts,x
    BNE ?.HasTiles
    JMP ?.Restore
?.HasTiles
else
    LDA.b #<count>
endif
    STA $07

    REP #$20
    TXA
    ASL A
    TAX
    LDA PoseStarts,x
    TAX
if <page> == 0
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
    BCC ?.FitsOam
    JMP ?.Restore
?.FitsOam
else
    SEP #$20
endif

    %DyxenPrepareDraw(<px>, <py>, <prop>, <flip>)

?.Tile
    %DyxenPrepareTile(<size>, <px>, <py>, <xt>, <yt>)
    BCC ?.Next
if <page> == 0
    PHY
    %DyxenWriteOamTile($0300, $0460, <tile>, <prop>, <flip>)
    PLY
    INY #4
else
    %DyxenWriteAvailableOam200(<tile>, <prop>, <flip>, 1)
    BCC ?.Restore
endif

?.Next
    INX
    DEC $07
    BNE ?.Tile
?.Restore
    SEP #$10
    PLX
endmacro

macro DyxenPrepareDraw(px, py, prop, flip)
    %DyxenConstantOffset(<px>, $00)
    %DyxenConstantOffset(<py>, $02)

if not(stringsequal("<prop>", "s"))
if (<prop>^<flip>) != 0
    LDA $64
    ORA.b #(<prop>^<flip>)
    STA $0E
endif
endif
endmacro

macro DyxenPrepareTile(size, px, py, xt, yt)
    %DyxenLoadTileField(<size>, Sizes)
    STA $0F

    REP #$20
    %DyxenTileCoordinate(<px>, $00, <xt>, $04)
    %DyxenTileCoordinate(<py>, $02, <yt>, $08)
    SEP #$20

    %DyxenValidateTile200()
endmacro

macro DyxenWriteAvailableOam200(tile, prop, flip, wide)
?Write:
if <wide>
    PHX
    SEP #$10
endif
    %DyxenFindOam200()
if <wide>
    REP #$10
    PLX
endif
    BCC ?.Done
    %DyxenWriteOamTile($0200, $0420, <tile>, <prop>, <flip>)
    SEC
?.Done
endmacro

macro DyxenConstantOffset(value, origin)
if not(stringsequal("<value>", "0")) && not(stringsequal("<value>", "s"))
    REP #$20
    LDA <origin>
    CLC
    ADC.w #(<value>&$FFFF)
    STA <origin>
    SEP #$20
endif
endmacro

macro DyxenWriteOamTile(oam, high, tile, prop, flip)
    LDA $04
    STA <oam>|!addr,y
    LDA $08
    STA (<oam>+1)|!addr,y
    %DyxenLoadTileField(<tile>, Tiles)
    STA (<oam>+2)|!addr,y
    %DyxenProperties(<prop>, <flip>)
    STA (<oam>+3)|!addr,y

    ; TAY would also copy hidden B in 8-bit A / 16-bit index mode.
    REP #$20
    TYA
    AND.w #$00FF
    LSR #2
    TAY
    SEP #$20
    LDA $05
    AND #$01
    ORA $0F
    STA <high>|!addr,y
endmacro

macro DyxenLoadTileField(value, table)
if stringsequal("<value>", "s")
    LDA <table>,x
else
    LDA.b #<value>
endif
endmacro

macro DyxenProperties(value, flip)
if stringsequal("<value>", "s")
    LDA Properties,x
if <flip> != 0
    EOR.b #<flip>
endif
    ORA $64
else
if (<value>^<flip>) == 0
    LDA $64
else
    LDA $0E
endif
endif
endmacro

; A is 16-bit on entry and exit.
macro DyxenTileCoordinate(value, origin, table, dest)
if stringsequal("<value>", "s")
    LDA <table>,x
    AND.w #$00FF
    EOR.w #$0080
    SEC
    SBC.w #$0080
    CLC
    ADC <origin>
else
    LDA <origin>
endif
    STA <dest>
endmacro
