; Install once in PIXI/routines/Dyxen.
if not(defined("DyxenOamLastFrame")) || not(defined("DyxenOamCursor")) || not(defined("DyxenOamSlots"))
    error "Configure the Dyxen frame byte, cursor and slot list in DyxenOamConfig.asm."
endif
assert !DyxenOamLastFrame != !DyxenOamCursor, "Use two distinct FreeRAM bytes for Dyxen OAM."

; C = success, Y = OAM offset. Preserves X and tile scratch.
?main:
    PHX

    LDA $13
    CMP.l !DyxenOamLastFrame
    BEQ +
    %DyxenResetOam200()
+
    LDA.l !DyxenOamCursor
    CMP.b #(?SlotsEnd-?Slots)
    BCC +
    LDA.b #(?SlotsEnd-?Slots)
+
    PHA                         ; Exclusive limit for the fallback scan.
    TAX
    ; Scan cursor..end first, then retry only the skipped prefix.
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
    BEQ ?.Free
    PLX
    INX
    BRA ?.Next

?.Free
    PLX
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
assert (?SlotsEnd-?Slots) >= 1 && (?SlotsEnd-?Slots) <= 64, "Configure 1 to 64 OAM slots."
