; A is 8-bit. $04/$08 are signed screen X/Y words; $0F is OAM size (0 or 2).
; C set if any part of the tile is visible. Preserves X, Y and the coordinates.
?main:
    LDA $0F
    REP #$20        ; Z still describes the size byte.
    BEQ ?.Small
    LDA.w #$FFF1
    BRA ?.SetLimit
?.Small
    LDA.w #$FFF9
?.SetLimit
    STA $0A

    LDA $04
    CMP.w #$0100
    BCC +
    CMP $0A
    BCC ?.Hidden
+
    LDA $08
    CMP.w #$00E0
    BCC ?.Visible
    CMP $0A
    BCC ?.Hidden
?.Visible
    SEP #$20
    SEC
RTL

?.Hidden
    SEP #$20
    CLC
RTL
