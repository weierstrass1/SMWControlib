; A and X are 8-bit. $00/$02 are screen X/Y words. Updates the Normal offscreen flags.
?main:
    STZ !15A0,x
    STZ !15C4,x
    STZ !186C,x
    LDA $01
    BEQ +
    INC !15A0,x
+
    REP #$20
    LDA $00
    CLC
    ADC.w #$0040
    CMP.w #$0180
    SEP #$20
    BCC +
    INC !15C4,x
+
    LDA !190F,x
    AND #$20
    BEQ +
    REP #$20
    LDA $02
    CLC
    ADC.w #$0020
    SEP #$20
    XBA
    BEQ +
    LDA #$02
    STA !186C,x
+
    REP #$20
    LDA $02
    CLC
    ADC.w #$0010
    SEP #$20
    XBA
    BEQ +
    INC !186C,x
+
RTL
