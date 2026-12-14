; Local indices. Map null entries to game pose 0.
DKCKlumpPoses:
    dl DKCKlumpPose0
    dl DKCKlumpPose1
    dl DKCKlumpPose2
    dl DKCKlumpPose3
    dl DKCKlumpPose4
    dl DKCKlumpPose5
    dl DKCKlumpPose6
    dl DKCKlumpPose7
    dl DKCKlumpPose8
    dl DKCKlumpPose9
    dl DKCKlumpPose10
    dl DKCKlumpPose11
    dl DKCKlumpPose12
    dl DKCKlumpPose13
    dl DKCKlumpPose14
    dl DKCKlumpPose15
    dl DKCKlumpPose16
    dl DKCKlumpPose17
    dl DKCKlumpPose18
    dl DKCKlumpPose19
    dl DKCKlumpPose20
    dl DKCKlumpPose21
    dl DKCKlumpPose22
    dl DKCKlumpPose23
    dl DKCKlumpPose24
    dl DKCKlumpPose25
    dl DKCKlumpPose26
    dl DKCKlumpPose27
    dl DKCKlumpPose28
    dl DKCKlumpPose29
    dl DKCKlumpPose30
    dl DKCKlumpPose31

DKCKlumpPose0:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $03,$1C   ; 8x8 group 2: count, first tile
    db $1F       ; DMA 1: tile count (992 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $70,$6A   ; $00       -16,  -22
    db $70,$7A   ; $02       -16,   -6
    db $75,$5A   ; $04       -11,  -38
    db $79,$8A   ; $06        -7,   10
    db $7F,$6C   ; $08        -1,  -20
    db $80,$7C   ; $0A         0,   -4

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $6D,$8C   ; $0C       -19,   12
    db $71,$89   ; $0D       -15,    9
    db $7E,$64   ; $0E        -2,  -28
    db $81,$5C   ; $0F         1,  -36

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $86,$64   ; $1C         6,  -28
    db $88,$71   ; $1D         8,  -15
    db $8F,$79   ; $1E        15,   -7

.GraphicsDMA1
    incbin "DKCKlump.bin":$000000..$0003E0
    assert bank(DKCKlumpPose0) == bank(pc()-1), "Pose 0 crosses a bank boundary"

DKCKlumpPose1:
.Header
    db $07       ; 16x16 count
    db $02,$0E   ; 8x8 group 1: count, first tile
    db $04,$1E   ; 8x8 group 2: count, first tile
    db $22       ; DMA 1: tile count (1088 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $66,$6A   ; $00       -26,  -22
    db $73,$5A   ; $02       -13,  -38
    db $76,$6A   ; $04       -10,  -22
    db $76,$7A   ; $06       -10,   -6
    db $76,$8A   ; $08       -10,   10
    db $86,$6B   ; $0A         6,  -21
    db $86,$7B   ; $0C         6,   -5

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $5E,$78   ; $0E       -34,   -8
    db $66,$7A   ; $0F       -26,   -6

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $6F,$89   ; $1E       -17,    9
    db $7F,$62   ; $1F        -1,  -30
    db $81,$5A   ; $20         1,  -38
    db $86,$64   ; $21         6,  -28

.GraphicsDMA1
    incbin "DKCKlump.bin":$0003E0..$000820
    assert bank(DKCKlumpPose1) == bank(pc()-1), "Pose 1 crosses a bank boundary"

DKCKlumpPose2:
.Header
    db $07       ; 16x16 count
    db $02,$0E   ; 8x8 group 1: count, first tile
    db $06,$1E   ; 8x8 group 2: count, first tile
    db $24       ; DMA 1: tile count (1152 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $65,$69   ; $00       -27,  -23
    db $72,$59   ; $02       -14,  -39
    db $75,$69   ; $04       -11,  -23
    db $75,$79   ; $06       -11,   -7
    db $79,$89   ; $08        -7,    9
    db $85,$6A   ; $0A         5,  -22
    db $85,$7A   ; $0C         5,   -6

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $5D,$75   ; $0E       -35,  -11
    db $64,$79   ; $0F       -28,   -7

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $69,$83   ; $1E       -23,    3
    db $71,$88   ; $1F       -15,    8
    db $76,$90   ; $20       -10,   16
    db $7E,$61   ; $21        -2,  -31
    db $7F,$59   ; $22        -1,  -39
    db $85,$63   ; $23         5,  -29

.GraphicsDMA1
    incbin "DKCKlump.bin":$000820..$000CA0
    assert bank(DKCKlumpPose2) == bank(pc()-1), "Pose 2 crosses a bank boundary"

DKCKlumpPose3:
.Header
    db $04       ; 16x16 count
    db $08,$08   ; 8x8 group 1: count, first tile
    db $09,$18   ; 8x8 group 2: count, first tile
    db $21       ; DMA 1: tile count (1056 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $6D,$7A   ; $00       -19,   -6
    db $6E,$6A   ; $02       -18,  -22
    db $73,$5A   ; $04       -13,  -38
    db $7C,$7C   ; $06        -4,   -4

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $6D,$89   ; $08       -19,    9
    db $75,$8A   ; $09       -11,   10
    db $76,$92   ; $0A       -10,   18
    db $7C,$6C   ; $0B        -4,  -20
    db $7D,$5C   ; $0C        -3,  -36
    db $7D,$74   ; $0D        -3,  -12
    db $7D,$8A   ; $0E        -3,   10
    db $7E,$64   ; $0F        -2,  -28

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $7E,$92   ; $18        -2,   18
    db $83,$6F   ; $19         3,  -17
    db $84,$5F   ; $1A         4,  -33
    db $84,$67   ; $1B         4,  -25
    db $85,$77   ; $1C         5,   -9
    db $85,$8A   ; $1D         5,   10
    db $8B,$6F   ; $1E        11,  -17
    db $8C,$7F   ; $1F        12,   -1
    db $8D,$77   ; $20        13,   -9

.GraphicsDMA1
    incbin "DKCKlump.bin":$000CA0..$0010C0
    assert bank(DKCKlumpPose3) == bank(pc()-1), "Pose 3 crosses a bank boundary"

DKCKlumpPose4:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $03,$1C   ; 8x8 group 2: count, first tile
    db $1F       ; DMA 1: tile count (992 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $71,$6A   ; $00       -15,  -22
    db $73,$8A   ; $02       -13,   10
    db $75,$7A   ; $04       -11,   -6
    db $7B,$60   ; $06        -5,  -32
    db $84,$71   ; $08         4,  -15
    db $85,$81   ; $0A         5,    1

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $6C,$8A   ; $0C       -20,   10
    db $74,$5A   ; $0D       -12,  -38
    db $74,$62   ; $0E       -12,  -30
    db $7C,$58   ; $0F        -4,  -40

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $7C,$6A   ; $1C        -4,  -22
    db $81,$72   ; $1D         1,  -14
    db $84,$69   ; $1E         4,  -23

.GraphicsDMA1
    incbin "DKCKlump.bin":$0010C0..$0014A0
    assert bank(DKCKlumpPose4) == bank(pc()-1), "Pose 4 crosses a bank boundary"

DKCKlumpPose5:
.Header
    db $03       ; 16x16 count
    db $0A,$06   ; 8x8 group 1: count, first tile
    db $06,$16   ; 8x8 group 2: count, first tile
    db $1C       ; DMA 1: tile count (896 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $75,$5C   ; $00       -11,  -36
    db $79,$82   ; $02        -7,    2
    db $84,$74   ; $04         4,  -12

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $6D,$8E   ; $06       -19,   14
    db $71,$89   ; $07       -15,    9
    db $73,$6C   ; $08       -13,  -20
    db $73,$86   ; $09       -13,    6
    db $74,$74   ; $0A       -12,  -12
    db $74,$7C   ; $0B       -12,   -4
    db $75,$91   ; $0C       -11,   17
    db $7B,$6C   ; $0D        -5,  -20
    db $7C,$72   ; $0E        -4,  -14
    db $7C,$7A   ; $0F        -4,   -6

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $83,$62   ; $16         3,  -30
    db $83,$6A   ; $17         3,  -22
    db $84,$6C   ; $18         4,  -20
    db $88,$84   ; $19         8,    4
    db $89,$8C   ; $1A         9,   12
    db $91,$8C   ; $1B        17,   12

.GraphicsDMA1
    incbin "DKCKlump.bin":$0014A0..$001820
    assert bank(DKCKlumpPose5) == bank(pc()-1), "Pose 5 crosses a bank boundary"

DKCKlumpPose6:
.Header
    db $06       ; 16x16 count
    db $03,$0C   ; 8x8 group 1: count, first tile
    db $00,$00   ; 8x8 group 2: count, first tile
    db $0F       ; DMA 1: tile count (480 bytes)
    db $10,$0C   ; DMA 2: destination, tile count (384 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $72,$8D   ; $00       -14,   13
    db $73,$6D   ; $02       -13,  -19
    db $73,$7D   ; $04       -13,   -3
    db $75,$5D   ; $06       -11,  -35
    db $83,$76   ; $08         3,  -10
    db $83,$86   ; $0A         3,    6

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $6B,$91   ; $0C       -21,   17
    db $83,$66   ; $0D         3,  -26
    db $83,$6E   ; $0E         3,  -18

.GraphicsDMA1
    incbin "DKCKlump.bin":$001820..$001A00

.GraphicsDMA2
    incbin "DKCKlump.bin":$001A00..$001B80
    assert bank(DKCKlumpPose6) == bank(pc()-1), "Pose 6 crosses a bank boundary"

DKCKlumpPose7:
.Header
    db $05       ; 16x16 count
    db $06,$0A   ; 8x8 group 1: count, first tile
    db $04,$1A   ; 8x8 group 2: count, first tile
    db $1E       ; DMA 1: tile count (960 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $72,$6C   ; $00       -14,  -20
    db $73,$7B   ; $02       -13,   -5
    db $7D,$61   ; $04        -3,  -31
    db $7E,$89   ; $06        -2,    9
    db $83,$79   ; $08         3,   -7

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $68,$8D   ; $0A       -24,   13
    db $70,$8E   ; $0B       -16,   14
    db $75,$5C   ; $0C       -11,  -36
    db $75,$64   ; $0D       -11,  -28
    db $76,$8B   ; $0E       -10,   11
    db $78,$93   ; $0F        -8,   19

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $7D,$59   ; $1A        -3,  -39
    db $7E,$71   ; $1B        -2,  -15
    db $80,$73   ; $1C         0,  -13
    db $86,$71   ; $1D         6,  -15

.GraphicsDMA1
    incbin "DKCKlump.bin":$001B80..$001F40
    assert bank(DKCKlumpPose7) == bank(pc()-1), "Pose 7 crosses a bank boundary"

DKCKlumpPose8:
.Header
    db $08       ; 16x16 count
    db $00,$00   ; 8x8 group 1: count, first tile
    db $00,$00   ; 8x8 group 2: count, first tile
    db $20       ; DMA 1: tile count (1024 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $69,$6C   ; $00       -23,  -20
    db $6F,$8B   ; $02       -17,   11
    db $71,$7B   ; $04       -15,   -5
    db $73,$5C   ; $06       -13,  -36
    db $78,$6B   ; $08        -8,  -21
    db $7F,$8B   ; $0A        -1,   11
    db $81,$7B   ; $0C         1,   -5
    db $87,$6D   ; $0E         7,  -19

.GraphicsDMA1
    incbin "DKCKlump.bin":$001F40..$002340
    assert bank(DKCKlumpPose8) == bank(pc()-1), "Pose 8 crosses a bank boundary"

DKCKlumpPose9:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $04,$1C   ; 8x8 group 2: count, first tile
    db $20       ; DMA 1: tile count (1024 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $75,$86   ; $00       -11,    6
    db $76,$66   ; $02       -10,  -26
    db $76,$76   ; $04       -10,  -10
    db $85,$77   ; $06         5,   -9
    db $85,$87   ; $08         5,    7
    db $86,$67   ; $0A         6,  -25

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $5F,$7B   ; $0C       -33,   -5
    db $66,$7C   ; $0D       -26,   -4
    db $6D,$89   ; $0E       -19,    9
    db $6E,$79   ; $0F       -18,   -7

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $6E,$81   ; $1C       -18,    1
    db $6F,$91   ; $1D       -17,   17
    db $81,$5F   ; $1E         1,  -33
    db $89,$62   ; $1F         9,  -30

.GraphicsDMA1
    incbin "DKCKlump.bin":$002340..$002740
    assert bank(DKCKlumpPose9) == bank(pc()-1), "Pose 9 crosses a bank boundary"

DKCKlumpPose10:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $07,$1C   ; 8x8 group 2: count, first tile
    db $23       ; DMA 1: tile count (1120 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $71,$89   ; $00       -15,    9
    db $74,$66   ; $02       -12,  -26
    db $79,$73   ; $04        -7,  -13
    db $7E,$83   ; $06        -2,    3
    db $83,$63   ; $08         3,  -29
    db $89,$73   ; $0A         9,  -13

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $5F,$79   ; $0C       -33,   -7
    db $64,$7E   ; $0D       -28,   -2
    db $69,$82   ; $0E       -23,    2
    db $6E,$81   ; $0F       -18,    1

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $71,$79   ; $1C       -15,   -7
    db $75,$62   ; $1D       -11,  -30
    db $76,$81   ; $1E       -10,    1
    db $7A,$56   ; $1F        -6,  -42
    db $7D,$5E   ; $20        -3,  -34
    db $85,$92   ; $21         5,   18
    db $8C,$94   ; $22        12,   20

.GraphicsDMA1
    incbin "DKCKlump.bin":$002740..$002BA0
    assert bank(DKCKlumpPose10) == bank(pc()-1), "Pose 10 crosses a bank boundary"

DKCKlumpPose11:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $07,$1C   ; 8x8 group 2: count, first tile
    db $23       ; DMA 1: tile count (1120 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $70,$5C   ; $00       -16,  -36
    db $70,$7C   ; $02       -16,   -4
    db $71,$6C   ; $04       -15,  -20
    db $7D,$7B   ; $06        -3,   -5
    db $85,$8B   ; $08         5,   11
    db $89,$73   ; $0A         9,  -13

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $65,$90   ; $0C       -27,   16
    db $6D,$8A   ; $0D       -19,   10
    db $6D,$92   ; $0E       -19,   18
    db $75,$8A   ; $0F       -11,   10

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $75,$92   ; $1C       -11,   18
    db $7D,$63   ; $1D        -3,  -29
    db $7D,$8B   ; $1E        -3,   11
    db $7E,$6B   ; $1F        -2,  -21
    db $81,$73   ; $20         1,  -13
    db $85,$63   ; $21         5,  -29
    db $86,$6B   ; $22         6,  -21

.GraphicsDMA1
    incbin "DKCKlump.bin":$002BA0..$003000
    assert bank(DKCKlumpPose11) == bank(pc()-1), "Pose 11 crosses a bank boundary"

DKCKlumpPose12:
.Header
    db $08       ; 16x16 count
    db $06,$20   ; 8x8 group 1: count, first tile
    db $00,$00   ; 8x8 group 2: count, first tile
    db $26       ; DMA 1: tile count (1216 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $6C,$5E   ; $00       -20,  -34
    db $6D,$6E   ; $02       -19,  -18
    db $70,$7E   ; $04       -16,   -2
    db $78,$65   ; $06        -8,  -27
    db $7A,$95   ; $08        -6,   21
    db $7C,$75   ; $0A        -4,  -11
    db $7C,$85   ; $0C        -4,    5
    db $87,$6F   ; $0E         7,  -17

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $6C,$89   ; $20       -20,    9
    db $72,$91   ; $21       -14,   17
    db $74,$8D   ; $22       -12,   13
    db $86,$89   ; $23         6,    9
    db $88,$91   ; $24         8,   17
    db $90,$91   ; $25        16,   17

.GraphicsDMA1
    incbin "DKCKlump.bin":$003000..$0034C0
    assert bank(DKCKlumpPose12) == bank(pc()-1), "Pose 12 crosses a bank boundary"

DKCKlumpPose13:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $06,$1C   ; 8x8 group 2: count, first tile
    db $22       ; DMA 1: tile count (1088 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $68,$61   ; $00       -24,  -31
    db $6E,$79   ; $02       -18,   -7
    db $72,$69   ; $04       -14,  -23
    db $7E,$79   ; $06        -2,   -7
    db $80,$89   ; $08         0,    9
    db $82,$6D   ; $0A         2,  -19

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $62,$6A   ; $0C       -30,  -22
    db $69,$72   ; $0D       -23,  -14
    db $6A,$71   ; $0E       -22,  -15
    db $70,$89   ; $0F       -16,    9

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $75,$91   ; $1C       -11,   17
    db $78,$89   ; $1D        -8,    9
    db $8B,$96   ; $1E        11,   22
    db $8B,$9E   ; $1F        11,   30
    db $90,$8F   ; $20        16,   15
    db $92,$88   ; $21        18,    8

.GraphicsDMA1
    incbin "DKCKlump.bin":$0034C0..$003900
    assert bank(DKCKlumpPose13) == bank(pc()-1), "Pose 13 crosses a bank boundary"

DKCKlumpPose14:
.Header
    db $05       ; 16x16 count
    db $06,$0A   ; 8x8 group 1: count, first tile
    db $04,$1A   ; 8x8 group 2: count, first tile
    db $1E       ; DMA 1: tile count (960 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $68,$78   ; $00       -24,   -8
    db $70,$6F   ; $02       -16,  -17
    db $75,$7F   ; $04       -11,   -1
    db $80,$70   ; $06         0,  -16
    db $85,$80   ; $08         5,    0

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $68,$70   ; $0A       -24,  -16
    db $69,$68   ; $0B       -23,  -24
    db $6D,$82   ; $0C       -19,    2
    db $6E,$8A   ; $0D       -18,   10
    db $76,$8F   ; $0E       -10,   15
    db $7E,$8E   ; $0F        -2,   14

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $86,$90   ; $1A         6,   16
    db $8E,$8E   ; $1B        14,   14
    db $95,$86   ; $1C        21,    6
    db $96,$8E   ; $1D        22,   14

.GraphicsDMA1
    incbin "DKCKlump.bin":$003900..$003CC0
    assert bank(DKCKlumpPose14) == bank(pc()-1), "Pose 14 crosses a bank boundary"

DKCKlumpPose15:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $05,$1C   ; 8x8 group 2: count, first tile
    db $21       ; DMA 1: tile count (1056 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $66,$6F   ; $00       -26,  -17
    db $69,$7F   ; $02       -23,   -1
    db $77,$83   ; $04        -9,    3
    db $7B,$74   ; $06        -5,  -12
    db $82,$87   ; $08         2,    7
    db $87,$77   ; $0A         7,   -9

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $72,$8E   ; $0C       -14,   14
    db $73,$73   ; $0D       -13,  -13
    db $76,$7B   ; $0E       -10,   -5
    db $7A,$93   ; $0F        -6,   19

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $92,$8B   ; $1C        18,   11
    db $95,$88   ; $1D        21,    8
    db $97,$78   ; $1E        23,   -8
    db $97,$80   ; $1F        23,    0
    db $9F,$79   ; $20        31,   -7

.GraphicsDMA1
    incbin "DKCKlump.bin":$003CC0..$0040E0
    assert bank(DKCKlumpPose15) == bank(pc()-1), "Pose 15 crosses a bank boundary"

DKCKlumpPose16:
.Header
    db $04       ; 16x16 count
    db $08,$08   ; 8x8 group 1: count, first tile
    db $03,$18   ; 8x8 group 2: count, first tile
    db $1B       ; DMA 1: tile count (864 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $71,$88   ; $00       -15,    8
    db $7E,$78   ; $02        -2,   -8
    db $81,$88   ; $04         1,    8
    db $8E,$7D   ; $06        14,   -3

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $5F,$72   ; $08       -33,  -14
    db $66,$78   ; $09       -26,   -8
    db $66,$7F   ; $0A       -26,   -1
    db $67,$70   ; $0B       -25,  -16
    db $6C,$87   ; $0C       -20,    7
    db $6E,$80   ; $0D       -18,    0
    db $73,$78   ; $0E       -13,   -8
    db $76,$80   ; $0F       -10,    0

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $8E,$75   ; $18        14,  -11
    db $94,$6C   ; $19        20,  -20
    db $94,$74   ; $1A        20,  -12

.GraphicsDMA1
    incbin "DKCKlump.bin":$0040E0..$004440
    assert bank(DKCKlumpPose16) == bank(pc()-1), "Pose 16 crosses a bank boundary"

DKCKlumpPose17:
.Header
    db $05       ; 16x16 count
    db $06,$0A   ; 8x8 group 1: count, first tile
    db $04,$1A   ; 8x8 group 2: count, first tile
    db $1E       ; DMA 1: tile count (960 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $72,$6C   ; $00       -14,  -20
    db $73,$7B   ; $02       -13,   -5
    db $7D,$61   ; $04        -3,  -31
    db $7E,$89   ; $06        -2,    9
    db $83,$79   ; $08         3,   -7

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $68,$8D   ; $0A       -24,   13
    db $70,$8E   ; $0B       -16,   14
    db $75,$5C   ; $0C       -11,  -36
    db $75,$64   ; $0D       -11,  -28
    db $76,$8B   ; $0E       -10,   11
    db $78,$93   ; $0F        -8,   19

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $7D,$59   ; $1A        -3,  -39
    db $7E,$71   ; $1B        -2,  -15
    db $80,$73   ; $1C         0,  -13
    db $86,$71   ; $1D         6,  -15

.GraphicsDMA1
    incbin "DKCKlump.bin":$004440..$004800
    assert bank(DKCKlumpPose17) == bank(pc()-1), "Pose 17 crosses a bank boundary"

DKCKlumpPose18:
.Header
    db $05       ; 16x16 count
    db $06,$0A   ; 8x8 group 1: count, first tile
    db $04,$1A   ; 8x8 group 2: count, first tile
    db $1E       ; DMA 1: tile count (960 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $70,$8D   ; $00       -16,   13
    db $72,$6D   ; $02       -14,  -19
    db $76,$7D   ; $04       -10,   -3
    db $7D,$62   ; $06        -3,  -30
    db $83,$7A   ; $08         3,   -6

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $69,$90   ; $0A       -23,   16
    db $75,$5D   ; $0B       -11,  -35
    db $75,$65   ; $0C       -11,  -27
    db $7D,$5A   ; $0D        -3,  -38
    db $7E,$72   ; $0E        -2,  -14
    db $80,$8D   ; $0F         0,   13

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $82,$75   ; $1A         2,  -11
    db $84,$85   ; $1B         4,    5
    db $86,$72   ; $1C         6,  -14
    db $88,$8F   ; $1D         8,   15

.GraphicsDMA1
    incbin "DKCKlump.bin":$004800..$004BC0
    assert bank(DKCKlumpPose18) == bank(pc()-1), "Pose 18 crosses a bank boundary"

DKCKlumpPose19:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $03,$1C   ; 8x8 group 2: count, first tile
    db $1F       ; DMA 1: tile count (992 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $71,$6F   ; $00       -15,  -17
    db $73,$7F   ; $02       -13,   -1
    db $7C,$62   ; $04        -4,  -30
    db $7E,$72   ; $06        -2,  -14
    db $7E,$8B   ; $08        -2,   11
    db $83,$7B   ; $0A         3,   -5

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $67,$8D   ; $0C       -25,   13
    db $6E,$8D   ; $0D       -18,   13
    db $74,$5F   ; $0E       -12,  -33
    db $74,$67   ; $0F       -12,  -25

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $76,$8F   ; $1C       -10,   15
    db $76,$93   ; $1D       -10,   19
    db $7C,$5A   ; $1E        -4,  -38

.GraphicsDMA1
    incbin "DKCKlump.bin":$004BC0..$004FA0
    assert bank(DKCKlumpPose19) == bank(pc()-1), "Pose 19 crosses a bank boundary"

DKCKlumpPose20:
.Header
    db $04       ; 16x16 count
    db $08,$08   ; 8x8 group 1: count, first tile
    db $04,$18   ; 8x8 group 2: count, first tile
    db $1C       ; DMA 1: tile count (896 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $70,$70   ; $00       -16,  -16
    db $70,$80   ; $02       -16,    0
    db $7F,$86   ; $04        -1,    6
    db $80,$76   ; $06         0,  -10

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $68,$8F   ; $08       -24,   15
    db $6F,$8D   ; $09       -17,   13
    db $76,$60   ; $0A       -10,  -32
    db $76,$68   ; $0B       -10,  -24
    db $77,$90   ; $0C        -9,   16
    db $78,$96   ; $0D        -8,   22
    db $7C,$66   ; $0E        -4,  -26
    db $7E,$5E   ; $0F        -2,  -34

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $7E,$6E   ; $18        -2,  -18
    db $84,$66   ; $19         4,  -26
    db $85,$6E   ; $1A         5,  -18
    db $90,$7D   ; $1B        16,   -3

.GraphicsDMA1
    incbin "DKCKlump.bin":$004FA0..$005320
    assert bank(DKCKlumpPose20) == bank(pc()-1), "Pose 20 crosses a bank boundary"

DKCKlumpPose21:
.Header
    db $05       ; 16x16 count
    db $06,$0A   ; 8x8 group 1: count, first tile
    db $04,$1A   ; 8x8 group 2: count, first tile
    db $1E       ; DMA 1: tile count (960 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $70,$6F   ; $00       -16,  -17
    db $70,$7F   ; $02       -16,   -1
    db $75,$5F   ; $04       -11,  -33
    db $7E,$8A   ; $06        -2,   10
    db $80,$7A   ; $08         0,   -6

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $67,$8D   ; $0A       -25,   13
    db $6E,$8D   ; $0B       -18,   13
    db $76,$8F   ; $0C       -10,   15
    db $78,$96   ; $0D        -8,   22
    db $7E,$6A   ; $0E        -2,  -22
    db $80,$62   ; $0F         0,  -30

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $80,$72   ; $1A         0,  -14
    db $84,$6A   ; $1B         4,  -22
    db $86,$72   ; $1C         6,  -14
    db $90,$7C   ; $1D        16,   -4

.GraphicsDMA1
    incbin "DKCKlump.bin":$005320..$0056E0
    assert bank(DKCKlumpPose21) == bank(pc()-1), "Pose 21 crosses a bank boundary"

DKCKlumpPose22:
.Header
    db $05       ; 16x16 count
    db $06,$0A   ; 8x8 group 1: count, first tile
    db $04,$1A   ; 8x8 group 2: count, first tile
    db $1E       ; DMA 1: tile count (960 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $71,$6E   ; $00       -15,  -18
    db $74,$7E   ; $02       -12,   -2
    db $7D,$63   ; $04        -3,  -29
    db $7E,$8B   ; $06        -2,   11
    db $83,$7B   ; $08         3,   -5

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $67,$8D   ; $0A       -25,   13
    db $6E,$8D   ; $0B       -18,   13
    db $75,$5E   ; $0C       -11,  -34
    db $75,$66   ; $0D       -11,  -26
    db $76,$8D   ; $0E       -10,   13
    db $76,$93   ; $0F       -10,   19

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $7D,$5B   ; $1A        -3,  -37
    db $7E,$73   ; $1B        -2,  -13
    db $81,$76   ; $1C         1,  -10
    db $86,$73   ; $1D         6,  -13

.GraphicsDMA1
    incbin "DKCKlump.bin":$0056E0..$005AA0
    assert bank(DKCKlumpPose22) == bank(pc()-1), "Pose 22 crosses a bank boundary"

DKCKlumpPose23:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $03,$1C   ; 8x8 group 2: count, first tile
    db $1F       ; DMA 1: tile count (992 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $6F,$8C   ; $00       -17,   12
    db $71,$6C   ; $02       -15,  -20
    db $74,$7C   ; $04       -12,   -4
    db $7B,$62   ; $06        -5,  -30
    db $7E,$89   ; $08        -2,    9
    db $84,$79   ; $0A         4,   -7

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $68,$8D   ; $0C       -24,   13
    db $74,$5C   ; $0D       -12,  -36
    db $74,$64   ; $0E       -12,  -28
    db $7C,$5A   ; $0F        -4,  -38

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $7E,$6C   ; $1C        -2,  -20
    db $81,$74   ; $1D         1,  -12
    db $86,$71   ; $1E         6,  -15

.GraphicsDMA1
    incbin "DKCKlump.bin":$005AA0..$005E80
    assert bank(DKCKlumpPose23) == bank(pc()-1), "Pose 23 crosses a bank boundary"

DKCKlumpPose24:
.Header
    db $05       ; 16x16 count
    db $06,$0A   ; 8x8 group 1: count, first tile
    db $04,$1A   ; 8x8 group 2: count, first tile
    db $1E       ; DMA 1: tile count (960 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $72,$7D   ; $00       -14,   -3
    db $78,$6D   ; $02        -8,  -19
    db $7A,$5D   ; $04        -6,  -35
    db $7E,$8D   ; $06        -2,   13
    db $86,$73   ; $08         6,  -13

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $65,$82   ; $0A       -27,    2
    db $6D,$86   ; $0B       -19,    6
    db $75,$92   ; $0C       -11,   18
    db $76,$8B   ; $0D       -10,   11
    db $76,$93   ; $0E       -10,   19
    db $82,$7D   ; $0F         2,   -3

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $82,$85   ; $1A         2,    5
    db $88,$63   ; $1B         8,  -29
    db $88,$6B   ; $1C         8,  -21
    db $8A,$83   ; $1D        10,    3

.GraphicsDMA1
    incbin "DKCKlump.bin":$005E80..$006240
    assert bank(DKCKlumpPose24) == bank(pc()-1), "Pose 24 crosses a bank boundary"

DKCKlumpPose25:
.Header
    db $07       ; 16x16 count
    db $02,$0E   ; 8x8 group 1: count, first tile
    db $02,$1E   ; 8x8 group 2: count, first tile
    db $20       ; DMA 1: tile count (1024 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $65,$78   ; $00       -27,   -8
    db $6D,$88   ; $02       -19,    8
    db $75,$7A   ; $04       -11,   -6
    db $77,$6A   ; $06        -9,  -22
    db $7D,$85   ; $08        -3,    5
    db $85,$75   ; $0A         5,  -11
    db $87,$65   ; $0C         7,  -27

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $70,$96   ; $0E       -16,   22
    db $74,$98   ; $0F       -12,   24

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $86,$5D   ; $1E         6,  -35
    db $8E,$60   ; $1F        14,  -32

.GraphicsDMA1
    incbin "DKCKlump.bin":$006240..$006640
    assert bank(DKCKlumpPose25) == bank(pc()-1), "Pose 25 crosses a bank boundary"

DKCKlumpPose26:
.Header
    db $07       ; 16x16 count
    db $02,$0E   ; 8x8 group 1: count, first tile
    db $01,$1E   ; 8x8 group 2: count, first tile
    db $1F       ; DMA 1: tile count (992 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $6E,$8C   ; $00       -18,   12
    db $74,$6C   ; $02       -12,  -20
    db $75,$7C   ; $04       -11,   -4
    db $76,$5C   ; $06       -10,  -36
    db $7D,$89   ; $08        -3,    9
    db $7F,$6D   ; $0A        -1,  -19
    db $85,$79   ; $0C         5,   -7

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $6B,$90   ; $0E       -21,   16
    db $6D,$84   ; $0F       -19,    4

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $84,$65   ; $1E         4,  -27

.GraphicsDMA1
    incbin "DKCKlump.bin":$006640..$006A20
    assert bank(DKCKlumpPose26) == bank(pc()-1), "Pose 26 crosses a bank boundary"

DKCKlumpPose27:
.Header
    db $07       ; 16x16 count
    db $02,$0E   ; 8x8 group 1: count, first tile
    db $05,$1E   ; 8x8 group 2: count, first tile
    db $23       ; DMA 1: tile count (1120 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $67,$6C   ; $00       -25,  -20
    db $6D,$8A   ; $02       -19,   10
    db $6F,$7A   ; $04       -17,   -6
    db $71,$5A   ; $06       -15,  -38
    db $72,$6A   ; $08       -14,  -22
    db $7D,$77   ; $0A        -3,   -9
    db $82,$67   ; $0C         2,  -25

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $59,$69   ; $0E       -39,  -23
    db $5F,$6E   ; $0F       -33,  -18

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $61,$66   ; $1E       -31,  -26
    db $7A,$87   ; $1F        -6,    7
    db $82,$85   ; $20         2,    5
    db $84,$8D   ; $21         4,   13
    db $89,$90   ; $22         9,   16

.GraphicsDMA1
    incbin "DKCKlump.bin":$006A20..$006E80
    assert bank(DKCKlumpPose27) == bank(pc()-1), "Pose 27 crosses a bank boundary"

DKCKlumpPose28:
.Header
    db $07       ; 16x16 count
    db $02,$0E   ; 8x8 group 1: count, first tile
    db $07,$1E   ; 8x8 group 2: count, first tile
    db $25       ; DMA 1: tile count (1184 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $65,$6E   ; $00       -27,  -18
    db $6C,$7E   ; $02       -20,   -2
    db $6C,$8E   ; $04       -20,   14
    db $6F,$5F   ; $06       -17,  -33
    db $70,$6F   ; $08       -16,  -17
    db $7C,$7E   ; $0A        -4,   -2
    db $80,$6E   ; $0C         0,  -18

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $57,$6D   ; $0E       -41,  -19
    db $5D,$6A   ; $0F       -35,  -22

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $5D,$72   ; $1E       -35,  -14
    db $79,$5F   ; $1F        -7,  -33
    db $7F,$67   ; $20        -1,  -25
    db $85,$85   ; $21         5,    5
    db $85,$8D   ; $22         5,   13
    db $87,$68   ; $23         7,  -24
    db $8D,$8E   ; $24        13,   14

.GraphicsDMA1
    incbin "DKCKlump.bin":$006E80..$007320
    assert bank(DKCKlumpPose28) == bank(pc()-1), "Pose 28 crosses a bank boundary"

DKCKlumpPose29:
.Header
    db $07       ; 16x16 count
    db $02,$0E   ; 8x8 group 1: count, first tile
    db $05,$1E   ; 8x8 group 2: count, first tile
    db $23       ; DMA 1: tile count (1120 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $70,$8C   ; $00       -16,   12
    db $71,$6C   ; $02       -15,  -20
    db $77,$7C   ; $04        -9,   -4
    db $78,$5C   ; $06        -8,  -36
    db $81,$6C   ; $08         1,  -20
    db $81,$87   ; $0A         1,    7
    db $87,$77   ; $0C         7,   -9

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $67,$65   ; $0E       -25,  -27
    db $6A,$89   ; $0F       -22,    9

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $6F,$61   ; $1E       -17,  -31
    db $6F,$69   ; $1F       -17,  -23
    db $6F,$84   ; $20       -17,    4
    db $86,$64   ; $21         6,  -28
    db $91,$73   ; $22        17,  -13

.GraphicsDMA1
    incbin "DKCKlump.bin":$007320..$007780
    assert bank(DKCKlumpPose29) == bank(pc()-1), "Pose 29 crosses a bank boundary"

DKCKlumpPose30:
.Header
    db $07       ; 16x16 count
    db $02,$0E   ; 8x8 group 1: count, first tile
    db $04,$1E   ; 8x8 group 2: count, first tile
    db $22       ; DMA 1: tile count (1088 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $6B,$78   ; $00       -21,   -8
    db $6B,$90   ; $02       -21,   16
    db $77,$7A   ; $04        -9,   -6
    db $78,$6A   ; $06        -8,  -22
    db $7E,$85   ; $08        -2,    5
    db $87,$75   ; $0A         7,  -11
    db $88,$65   ; $0C         8,  -27

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $6E,$88   ; $0E       -18,    8
    db $76,$88   ; $0F       -10,    8

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $87,$5D   ; $1E         7,  -35
    db $8F,$60   ; $1F        15,  -32
    db $91,$75   ; $20        17,  -11
    db $99,$76   ; $21        25,  -10

.GraphicsDMA1
    incbin "DKCKlump.bin":$007780..$007BC0
    assert bank(DKCKlumpPose30) == bank(pc()-1), "Pose 30 crosses a bank boundary"

DKCKlumpPose31:
.Header
    db $06       ; 16x16 count
    db $04,$0C   ; 8x8 group 1: count, first tile
    db $02,$1C   ; 8x8 group 2: count, first tile
    db $1E       ; DMA 1: tile count (960 bytes)
    db $00,$00   ; DMA 2: destination, tile count (0 bytes)

.Tiles16x16
    ;  X,  Y     Tile     Offset X, Y
    db $6E,$8A   ; $00       -18,   10
    db $76,$7A   ; $02       -10,   -6
    db $78,$6A   ; $04        -8,  -22
    db $7E,$85   ; $06        -2,    5
    db $86,$75   ; $08         6,  -11
    db $88,$65   ; $0A         8,  -27

.Tiles8x8Group1
    ;  X,  Y     Tile     Offset X, Y
    db $61,$78   ; $0C       -31,   -8
    db $66,$80   ; $0D       -26,    0
    db $6E,$82   ; $0E       -18,    2
    db $72,$96   ; $0F       -14,   22

.Tiles8x8Group2
    ;  X,  Y     Tile     Offset X, Y
    db $87,$5D   ; $1C         7,  -35
    db $8F,$60   ; $1D        15,  -32

.GraphicsDMA1
    incbin "DKCKlump.bin":$007BC0..$007F80
    assert bank(DKCKlumpPose31) == bank(pc()-1), "Pose 31 crosses a bank boundary"

DKCKlumpPalette:
    incbin "DKCKlumpPal.bin"
