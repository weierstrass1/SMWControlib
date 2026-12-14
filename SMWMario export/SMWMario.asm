incsrc "../NormalSpriteDefines.asm"

;#incdri "DynamicXtreme/SMWMario.drawinfo"
;#incdyn "DynamicXtreme/SMWMario.dynamicinfo"

!Section1LastPoseHashIndex = !SpriteMiscTable13

print "INIT ",pc
    LDA.b #!RenderBoxXDistanceOutOfScreenSMWMario
    STA !RenderXDistanceOutOfScreen,x
    LDA.b #!RenderBoxYDistanceOutOfScreenSMWMario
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
    STA !Section1LastPoseHashIndex,x
    LDA DX_Timer
    EOR #$80
    STA !SafeFrameLowByte,x
    LDA #$00
    STA !Palette,x

    LDA #$00
    JSR InitWrapperChangeAnimationFromStart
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

    LDA #$FF
    STA !Section1LastPoseHashIndex,x
    LDA !LockAnimationFlag
    BNE ..Return

    LDA #$00
    %SubOffScreen()
    STZ $8A
    JSR AnimationRoutine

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

    STZ $8A
    JSR AnimationRoutine

..Return
RTS

PoseManagement:
    %DXAllowedGamemode()
    BEQ .UseLast

    LDA DX_Timer
    CMP !SafeFrameLowByte,x
    BNE .CheckPose
    LDA DX_Timer+1
    CMP !SafeFrameHighByte,x
    BEQ .UseLast

.CheckPose
    LDA !PoseIndex,x
    CMP !LastPoseIndex,x
    BNE .Prepare

.UseLast
    LDA !LastPoseIndex,x
    CMP #$FF
    BNE +
    CLC
RTS
+
    LDA !PoseIndex,x
    CMP !LastPoseIndex,x
    BNE +
    LDA !GlobalFlip,x
    EOR !LocalFlip,x
    STA !LastFlip,x
+
    SEC
RTS
.Prepare
    LDA !LastPoseIndex,x
    PHA
    LDA !LastFlip,x
    PHA
    LDA !LastPoseHashIndex,x
    PHA
    JSR LoadSection0
    BCC .Restore0
    LDA !Section1LastPoseHashIndex,x
    PHA
    JSR LoadSection1
    BCC .Restore1
    REP #$21
    TSC
    ADC #$0004
    TCS
    SEP #$20
    BRA .UseLast
.Restore1
    PLA
    STA !Section1LastPoseHashIndex,x
.Restore0
    PLA
    STA !LastPoseHashIndex,x
    PLA
    STA !LastFlip,x
    PLA
    STA !LastPoseIndex,x
    BRA .UseLast

LoadSection0:
    LDA !PoseIndex,x
    TAY
    LDA .Mapper,y
    CMP #$FF
    BNE +
    STA !LastPoseHashIndex,x
    LDA DX_Timer
    STA !SafeFrameLowByte,x
    LDA DX_Timer+1
    STA !SafeFrameHighByte,x
    LDA !PoseIndex,x
    STA !LastPoseIndex,x
    SEC
RTS
+
    REP #$21
    AND #$00FF
    ADC #!DynamicPoseIDSMWMario000
    !UploadWithoutPoseOffset
RTS

.Mapper:
    db $00,$01,$02,$03,$04,$00,$05,$06,$07,$FF,$08,$08,$09,$0A,$0B,$0C
    db $0D,$00,$0E,$0F,$10,$11,$12,$13,$14,$15,$15,$15,$16,$17,$15,$18
    db $19,$1A,$08,$1B,$1C,$1A,$1D,$1E,$1F,$20,$21,$22,$1D,$23,$18,$08
    db $1F,$24,$25,$26,$27,$0A,$0A,$28,$29,$2A

LoadSection1:
    LDA !PoseIndex,x
    TAY
    LDA .Mapper,y
    CMP #$FF
    BNE +
    STA !Section1LastPoseHashIndex,x
    SEC
RTS
+
    REP #$21
    AND #$00FF
    ADC #!DynamicPoseIDSMWMario043
    %Upload(2, 0, 0, 0, 1, "$02", "$03", "!PoseIndex,x", "!LastPoseIndex,x", "!Section1LastPoseHashIndex,x", $00, $00, $00)

.Mapper:
    db $FF,$FF,$FF,$FF,$FF,$FF,$00,$00,$00,$01,$02,$03,$FF,$FF,$FF,$FF
    db $FF,$FF,$FF,$FF,$04,$FF,$FF,$FF,$04,$05,$06,$FF,$FF,$FF,$05,$FF
    db $FF,$01,$FF,$FF,$FF,$02,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF
    db $FF,$FF,$FF,$FF,$FF,$07,$08,$FF,$FF,$FF

Draw:
    JSR DrawSection0ForPose
    JSR DrawSection1ForPose
RTS

DrawSection0ForPose:
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam

    LDA !LastPoseIndex,x
    TAY
    LDA .Mapper,y
    CMP #$FF
    BNE +
RTS
+

    REP #$21
    AND #$00FF
    ADC #!PoseIDSMWMario_Frame0
    !DXDraw
RTS

.Mapper:
    db $00,$01,$02,$03,$04,$00,$05,$06,$07,$FF,$08,$09,$0A,$0B,$0C,$0D
    db $0E,$00,$0F,$0F,$10,$11,$12,$00,$10,$13,$13,$14,$15,$04,$13,$0F
    db $16,$0F,$17,$18,$19,$0F,$0F,$0F,$0F,$0F,$1A,$1B,$0F,$0F,$0F,$17
    db $0F,$1C,$1D,$03,$1E,$1F,$20,$21,$22,$23

DrawSection1ForPose:
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam

    LDA !LastPoseIndex,x
    TAY
    LDA .Mapper,y
    CMP #$FF
    BNE +
RTS
+

    REP #$21
    AND #$00FF
    ADC #!PoseIDSMWMario_Frame36
    %Draw(0, 1, "!Section1LastPoseHashIndex,x", "!LastFlip,x", "!Palette,x", "!NormalXLow,x", "!NormalXHigh,x", "!NormalYLow,x", "!NormalYHigh,x")

.Mapper:
    db $FF,$FF,$FF,$FF,$FF,$FF,$00,$01,$01,$02,$03,$04,$FF,$FF,$FF,$FF
    db $FF,$FF,$FF,$FF,$05,$FF,$FF,$FF,$05,$06,$07,$FF,$FF,$FF,$06,$FF
    db $FF,$08,$FF,$FF,$FF,$09,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF
    db $FF,$FF,$FF,$FF,$FF,$0A,$0B,$FF,$FF,$FF

InitWrapperChangeAnimationFromStart:
    PHB
    PHK
    PLB

    JSR ChangeAnimationFromStart
    PLB
RTS

ChangeAnimationFromStart:
    STA !AnimationIndex,x
    LDA #$00
    JSR ChangeAnimation
RTS

; A = step within the animation selected by !AnimationIndex,x.
ChangeAnimation:
    PHA
    JSR CalculateAnimationOffset

    SEP #$20
    PLA
    JSR ApplyAnimationPose

    LDA #$01
    STA $8A
RTS

AnimationRoutine:
    LDA $8A
    BNE .Return

    LDA !AnimationTimer,x
    BEQ .Advance
    CMP #$FF
    BEQ .Return

    DEC A
    STA !AnimationTimer,x
.Return
RTS

.Advance
    JSR CalculateAnimationOffset

    LDA !AnimationPoseIndex,x
    AND.w #$00FF
    CLC
    ADC $00
    TAY

    SEP #$20
    LDA NextPoses,y

; A = next step within this animation, X/Y are 16-bit, $00 = table start.
ApplyAnimationPose:
    STA !AnimationPoseIndex,x

    REP #$20
    AND.w #$00FF
    CLC
    ADC $00
    TAY
    SEP #$20

    LDA Poses,y
    STA !PoseIndex,x
    LDA Times,y
    STA !AnimationTimer,x

    LDA Flips,y
    STA !LocalFlip,x
    SEP #$10
RTS

; Leaves A and indices in 16-bit mode and the animation start in $00-$01.
CalculateAnimationOffset:
    REP #$30
    LDA !AnimationIndex,x
    AND.w #$00FF
    ASL A
    TAY
    LDA AnimationStarts,y
    STA $00
RTS

incsrc "SMWMarioAnimations.asm"
