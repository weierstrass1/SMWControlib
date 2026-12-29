; A is 8-bit. Refreshes the frame stamp and resets the shared cursor.
?main:
    LDA $13
    STA.l !DyxenOamLastFrame
    LDA #$00
    STA.l !DyxenOamCursor
RTL
