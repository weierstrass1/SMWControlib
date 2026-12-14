incsrc "../NormalSpriteDefines.asm"

;#incdri "DynamicXtreme/DKC2Klobber.drawinfo"
;#incdyn "DynamicXtreme/DKC2Klobber.dynamicinfo"

print "INIT ",pc
    LDA.b #!RenderBoxXDistanceOutOfScreenDKC2Klobber
    STA !RenderXDistanceOutOfScreen,x
    LDA.b #!RenderBoxYDistanceOutOfScreenDKC2Klobber
    STA !RenderYDistanceOutOfScreen,x

    LDA #$00
    STA !PoseIndex,x
    STA !LocalFlip,x
    STA !LastFlip,x
    LDA !ExtraBits,x
    LSR #2
    AND #$01
    STA !GlobalFlip,x


    LDA #$FF
    STA !LastPoseHashIndex,x
    STA !LastPoseIndex,x
    LDA DX_Timer
    EOR #$80
    STA !SafeFrameLowByte,x
    LDA !166E,x
    AND #$0E
    STA !Palette,x
RTL

print "MAIN ",pc
    PHB
    PHK
    PLB
    JSR SpriteCode
    PLB
RTL

SpriteCode:
    !RenderBox
    BCS .LongRoutine

.ShortRoutine

    LDA !166E,x
    AND #$0E
    STA !Palette,x
    LDA !LockAnimationFlag
    BNE ..Return

    LDA #$00
    %SubOffScreen()

..Return
RTS

.LongRoutine

    JSR PoseManagement
    BCS +
RTS
+
    JSR Draw

    LDA !LockAnimationFlag
    BNE ..Return


..Return
RTS

PoseManagement:
    LDA !PoseIndex,x
    TAY
    LDA .Mapper,y
    REP #$21
    AND #$00FF
    ADC #!DynamicPoseIDDKC2Klobber000
    !UploadWithoutPoseOffset
RTS

.Mapper:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04
    db $05,$06,$07,$08,$09,$0A,$0B,$0C,$0D,$00

Draw:
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam

    LDA !LastPoseIndex,x
    TAY
    LDA .Mapper,y

    REP #$21
    AND #$00FF
    ADC #!PoseIDDKC2Klobber_Frame0
    !DXDraw
RTS

.Mapper:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07
    db $08,$09,$0A,$0B,$0C,$0D,$0E,$0F,$10,$11
