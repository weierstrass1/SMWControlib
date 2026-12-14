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
>LocalFlip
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
