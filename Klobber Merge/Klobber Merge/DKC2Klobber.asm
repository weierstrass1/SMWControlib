incsrc "../NormalSpriteDefines.asm"

;#incdri "DynamicXtreme/Head.drawinfo"
;#incdyn "DynamicXtreme/Head.dynamicinfo"
;#incdri "DynamicXtreme/FrontFoot.drawinfo"
;#incdyn "DynamicXtreme/FrontFoot.dynamicinfo"
;#incdri "DynamicXtreme/BackFoot.drawinfo"
;#incdyn "DynamicXtreme/BackFoot.dynamicinfo"
;#incdri "DynamicXtreme/NormalBarrel.drawinfo"
;#incdyn "DynamicXtreme/NormalBarrel.dynamicinfo"
;#incdri "DynamicXtreme/WeakBarrel.drawinfo"
;#incdyn "DynamicXtreme/WeakBarrel.dynamicinfo"
;#incdri "DynamicXtreme/SkullBarrel.drawinfo"
;#incdyn "DynamicXtreme/SkullBarrel.dynamicinfo"
;#incdri "DynamicXtreme/SteelBarrel.drawinfo"
;#incdyn "DynamicXtreme/SteelBarrel.dynamicinfo"
;#incdri "DynamicXtreme/OilBarrel.drawinfo"
;#incdyn "DynamicXtreme/OilBarrel.dynamicinfo"
;#incdri "DynamicXtreme/TNTBarrel.drawinfo"
;#incdyn "DynamicXtreme/TNTBarrel.dynamicinfo"
;#inchbi "HitmanTool/NormalBarrel.hitboxinfo"
;#inchbi "HitmanTool/WeakBarrel.hitboxinfo"
;#inchbi "HitmanTool/SkullBarrel.hitboxinfo"
;#inchbi "HitmanTool/SteelBarrel.hitboxinfo"
;#inchbi "HitmanTool/OilBarrel.hitboxinfo"
;#inchbi "HitmanTool/TNTBarrel.hitboxinfo"
;#inchmprop "HitmanTool/Head.hitman.json"

!FrontFootLastPoseHashIndex = !SpriteMiscTable13
!BackFootLastPoseHashIndex = !SpriteMiscTable14
!BarrelLastPoseHashIndex = !SpriteMiscTable15
!BarrelLastVersion = !SpriteMiscTable16
!BarrelPalette = !SpriteMiscTable17

!KlobberDeathVersion = $06

print "INIT ",pc
    LDA.b #(max(max(max(max(max(max(max(max(!RenderBoxXDistanceOutOfScreenHead,!RenderBoxXDistanceOutOfScreenFrontFoot),!RenderBoxXDistanceOutOfScreenBackFoot),!RenderBoxXDistanceOutOfScreenNormalBarrel),!RenderBoxXDistanceOutOfScreenWeakBarrel),!RenderBoxXDistanceOutOfScreenSkullBarrel),!RenderBoxXDistanceOutOfScreenSteelBarrel),!RenderBoxXDistanceOutOfScreenOilBarrel),!RenderBoxXDistanceOutOfScreenTNTBarrel)+8)
    STA !RenderXDistanceOutOfScreen,x
    LDA.b #(max(max(max(max(max(max(max(max(!RenderBoxYDistanceOutOfScreenHead,!RenderBoxYDistanceOutOfScreenFrontFoot),!RenderBoxYDistanceOutOfScreenBackFoot),!RenderBoxYDistanceOutOfScreenNormalBarrel),!RenderBoxYDistanceOutOfScreenWeakBarrel),!RenderBoxYDistanceOutOfScreenSkullBarrel),!RenderBoxYDistanceOutOfScreenSteelBarrel),!RenderBoxYDistanceOutOfScreenOilBarrel),!RenderBoxYDistanceOutOfScreenTNTBarrel)+6)
    STA !RenderYDistanceOutOfScreen,x

    LDA !ExtraBits,x
    LSR #2
    AND #$01
    STA !GlobalFlip,x

    LDA !ExtraByte1,x
    AND #$0F
    CMP #$07
    BCC +
    LDA #$00
+
    STA !Version,x

    LDA #$00
    STA !LocalFlip,x
    STA !LastFlip,x
    STA !PlayerIsAbove,x

    LDA #$FF
    STA !LastPoseHashIndex,x
    STA !FrontFootLastPoseHashIndex,x
    STA !BackFootLastPoseHashIndex,x
    STA !BarrelLastPoseHashIndex,x
    STA !LastPoseIndex,x
    STA !Palette,x
    STA !LastVersion,x
    STA !BarrelPalette,x
    STA !BarrelLastVersion,x
    LDA DX_Timer
    EOR #$80
    STA !SafeFrameLowByte,x

    LDA !Version,x
    TAY
    LDA #$00
    CPY #!KlobberDeathVersion
    BNE +
    LDA #$04
+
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

    LDA #$FF
    STA !FrontFootLastPoseHashIndex,x
    STA !BackFootLastPoseHashIndex,x
    STA !BarrelLastPoseHashIndex,x
    STA !BarrelPalette,x
    STA !BarrelLastVersion,x

    LDA !LockAnimationFlag
    BNE .Return
    LDA #$00
    %SubOffScreen()
    BRA .Animate

.LongRoutine
    JSR PaletteManagement
    BCC .Return
    JSR PoseManagement
    BCC .Return
    JSR Draw

    LDA !LockAnimationFlag
    BNE .Return
    JSR InteractMarioSprite

.Animate
    STZ $8A
    JSR AnimationRoutine
.Return
RTS

PaletteManagement:
    JSR LoadSharedPalette
    BCC .Return

    REP #$20
    LDA.w #!NormalBarrelPaletteTableOffset
    JSL AssignBarrelPalette
.Return
RTS

LoadSharedPalette:
    REP #$20
    LDA.w #!HeadPaletteTableOffset
    !PaletteAssignment
RTS

AssignBarrelPalette:
    %PaletteAssignment(1, "!BarrelPalette,x", "!PaletteAssignmentOption,x", "!PaletteOption,x", "!Version,x", "!BarrelLastVersion,x", #$FE, "!CustomSpriteNumber,x")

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
    CMP !PoseIndex,x
    BNE +
    LDA !GlobalFlip,x
    EOR !LocalFlip,x
    STA !LastFlip,x
+
    JSR UpdateSectionTimers
    SEC
RTS

.Prepare
    LDA DX_Timer
    STA !SafeFrameLowByte,x
    LDA DX_Timer+1
    STA !SafeFrameHighByte,x
    LDA !LastPoseHashIndex,x
    PHA
    JSR LoadHead
    BCC .Restore0
    LDA !FrontFootLastPoseHashIndex,x
    PHA
    JSR LoadFront
    BCC .Restore1
    LDA !BackFootLastPoseHashIndex,x
    PHA
    JSR LoadBack
    BCC .Restore2
    LDA !BarrelLastPoseHashIndex,x
    PHA
    JSR LoadBarrel
    BCC .RestoreBarrel

    REP #$21
    TSC
    ADC.w #$0004
    TCS
    SEP #$20
    LDA !PoseIndex,x
    STA !LastPoseIndex,x
    BRA .UseLast

.RestoreBarrel
    PLA
    STA !BarrelLastPoseHashIndex,x
.Restore2
    PLA
    STA !BackFootLastPoseHashIndex,x
.Restore1
    PLA
    STA !FrontFootLastPoseHashIndex,x
.Restore0
    PLA
    STA !LastPoseHashIndex,x
    JMP .UseLast

UpdateSectionTimers:
    LDA !LastPoseHashIndex,x
    JSR TouchHash
    LDA !FrontFootLastPoseHashIndex,x
    JSR TouchHash
    LDA !BackFootLastPoseHashIndex,x
    JSR TouchHash
    LDA !BarrelLastPoseHashIndex,x
    JSR TouchHash
RTS

TouchHash:
    CMP #$FF
    BEQ .Return
    ASL A
    TAX
    LDA DX_Timer
    STA DX_Dynamic_Pose_TimeLastUse,x
    LDA DX_Timer+1
    STA DX_Dynamic_Pose_TimeLastUse+1,x
    LDX !SpriteIndex
.Return
RTS

LoadHead:
    LDA !PoseIndex,x
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDHead000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!LastPoseHashIndex,x", $00, $00, $00)
RTS

LoadFront:
    LDA !PoseIndex,x
    TAY
    LDA FrontPoses,y
    CMP #$FF
    BNE +
    STA !FrontFootLastPoseHashIndex,x
    SEC
RTS
+
    TAY
    LDA FrontGraphics,y
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDFrontFoot000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!FrontFootLastPoseHashIndex,x", $00, $00, $00)
RTS

FrontPoses:
    db $FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$00,$01,$02,$03,$04,$05,$06
    db $07,$08,$09,$0A,$0B,$0C,$0D,$0E,$0F,$10
FrontGraphics:
    db $00,$01,$02,$03,$04,$05,$06,$07,$08,$00,$09,$09,$0A,$01,$0B,$0C
    db $03

DrawFront:
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam
    JSR OffsetIndex
    LDA FrontOffsets,y
    JSR MirrorXOffset
    STZ $8B
    LDA !LastPoseIndex,x
    TAY
    LDA FrontPoses,y
    CMP #$FF
    BEQ .Return
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDFrontFoot_Frame0
    %Draw(1, 1, "!FrontFootLastPoseHashIndex,x", "!LastFlip,x", "!Palette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
.Return
RTS

LoadBack:
    LDA !PoseIndex,x
    TAY
    LDA BackPoses,y
    CMP #$FF
    BNE +
    STA !BackFootLastPoseHashIndex,x
    SEC
RTS
+
    TAY
    LDA BackGraphics,y
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDBackFoot000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!BackFootLastPoseHashIndex,x", $00, $00, $00)
RTS

BackPoses:
    db $FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$00,$01,$FF,$FF,$02,$03
    db $04,$05,$06,$07,$08,$09,$FF,$0A,$0B,$FF
BackGraphics:
    db $00,$01,$00,$02,$02,$03,$01,$04,$04,$03,$05,$05

DrawBack:
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam
    JSR OffsetIndex
    LDA BackOffsets,y
    JSR MirrorXOffset
    STZ $8B
    LDA !LastPoseIndex,x
    TAY
    LDA BackPoses,y
    CMP #$FF
    BEQ .Return
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDBackFoot_Frame0
    %Draw(1, 1, "!BackFootLastPoseHashIndex,x", "!LastFlip,x", "!Palette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
.Return
RTS

Draw:
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam
if !sa1
    JSR DrawHead
    JSR DrawFront
    JSR DrawBarrel
    JMP DrawBack
else
    JSR DrawBack
    JSR DrawBarrel
    JSR DrawFront
    JMP DrawHead
endif

DrawHead:
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam
    LDA !Version,x
    TAY
    LDA HeadOffsets,y
    STA $8B
    STZ $8A
    REP #$21
    LDA !LastPoseIndex,x
    AND.w #$00FF
    ADC.w #!PoseIDHead_Frame0
    %Draw(1, 1, "!LastPoseHashIndex,x", "!LastFlip,x", "!Palette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")

OffsetIndex:
    LDA !Version,x
    TAY
    LDA OffsetStarts,y
    CLC
    ADC !LastPoseIndex,x
    TAY
RTS

MirrorXOffset:
    STA $8A
    LDA !LastFlip,x
    AND #$01
    BEQ .Return
    LDA $8A
    EOR #$FF
    INC A
    STA $8A
.Return
RTS

InteractMarioSprite:
    LDA !LastFlip,x
    STA.b !HitmanSprite1Flip
    LDA !Version,x
    ASL A
    TAY
    REP #$21
    LDA !LastPoseIndex,x
    AND.w #$00FF
    ADC HitboxContexts,y
    JSL !Hitman_Base_PlayerNormalSpriteInteraction
    BCS DefaultAction
RTS

DefaultAction:
RTS

HitboxContexts:
    dw !NormalBarrelHitboxContext,!WeakBarrelHitboxContext,!SkullBarrelHitboxContext,!SteelBarrelHitboxContext,!OilBarrelHitboxContext,!TNTBarrelHitboxContext,!NormalBarrelHitboxContext

HeadOffsets:
    db $03,$03,$00,$06,$00,$03,$03
OffsetStarts:
    db $00,$1A,$34,$4E,$68,$82,$00
FrontOffsets:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$02,$08,$07
    db $05,$00,$00,$00,$01,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00,$00,$00,$00,$00,$FF,$01,$04,$07,$08,$07,$01,$01,$01,$02,$02
    db $01,$FF,$00,$01,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$FF,$00
    db $00,$02,$0A,$09,$07,$00,$00,$00,$01,$00,$00,$00,$FF,$01,$00,$00
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$FF,$00,$02,$09,$08,$06,$00
    db $00,$00,$01,$00,$00,$FE,$FF,$FF,$00,$00,$00,$00,$00,$00,$00,$00
    db $00,$00,$FF,$00,$00,$02,$05,$06,$04,$00,$00,$00,$01,$00,$00,$00
    db $00,$01,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$FF,$FF,$00,$05
    db $08,$08,$06,$00,$00,$00,$01,$00,$00,$00,$00,$00
BackOffsets:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$FF,$FC
    db $F9,$00,$00,$00,$01,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00,$00,$00,$00,$00,$FF,$00,$00,$FF,$FE,$FE,$01,$01,$01,$02,$02
    db $00,$FF,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$FF,$00
    db $00,$00,$FD,$FA,$F7,$00,$00,$00,$01,$00,$00,$00,$FF,$00,$00,$00
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$FF,$00,$00,$FE,$FB,$F8,$00
    db $00,$00,$01,$00,$00,$FE,$FF,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00,$00,$FF,$00,$00,$00,$FE,$FD,$FC,$00,$00,$00,$01,$00,$00,$00
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$FF,$FF,$00,$00
    db $FF,$FC,$F9,$00,$00,$00,$01,$00,$00,$00,$00,$00

LoadBarrel:
    LDA !PoseIndex,x
    TAY
    JSR BarrelPoseOffset
    LDA BarrelGraphicOffsets,y
    TAY
    LDA !Version,x
    ASL A
    STA $02
    TYA
    LDY $02
    REP #$21
    AND.w #$00FF
    ADC BarrelDynamicBases,y
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!BarrelLastPoseHashIndex,x", $00, $00, $00)
RTS

DrawBarrel:
    STZ !PropParam
    LDA #$02
    STA !MaxTilePriorityParam

    LDA !LastPoseIndex,x
    TAY
    JSR BarrelPoseOffset
    LDA BarrelDrawOffsets,y
    TAY
    LDA !Version,x
    ASL A
    STA $02
    TYA
    LDY $02
    REP #$21
    AND.w #$00FF
    ADC BarrelDrawBases,y
    %Draw(0, 1, "!BarrelLastPoseHashIndex,x", "!LastFlip,x", "!BarrelPalette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")

BarrelPoseOffset:
    TYA
    STA $02
    LDA !Version,x
    TAY
    LDA $02
    CLC
    ADC OffsetStarts,y
    TAY
RTS

BarrelDynamicBases:
    dw !DynamicPoseIDNormalBarrel000,!DynamicPoseIDWeakBarrel000,!DynamicPoseIDSkullBarrel000,!DynamicPoseIDSteelBarrel000,!DynamicPoseIDOilBarrel000,!DynamicPoseIDTNTBarrel000,!DynamicPoseIDNormalBarrel000

BarrelDrawBases:
    dw !PoseIDNormalBarrel_Frame0,!PoseIDWeakBarrel_Frame0,!PoseIDSkullBarrel_Frame0,!PoseIDSteelBarrel_Frame0,!PoseIDOilBarrel_Frame0,!PoseIDTNTBarrel_Frame0,!PoseIDNormalBarrel_Frame0

BarrelGraphicOffsets:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04
    db $05,$06,$07,$08,$09,$0A,$0B,$0C,$0D,$00,$00,$00,$00,$00,$00,$00
    db $00,$00,$00,$00,$00,$00,$01,$02,$00,$03,$04,$03,$00,$00,$01,$05
    db $05,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $01,$01,$02,$03,$04,$05,$03,$06,$01,$07,$07,$00,$00,$00,$00,$00
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$00,$03,$04,$03
    db $00,$00,$01,$01,$01,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00,$00,$00,$00,$01,$01,$02,$03,$04,$05,$05,$00,$01,$06,$06,$00
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02
    db $03,$04,$05,$06,$07,$08,$09,$0A,$0B,$00,$00,$0C

BarrelDrawOffsets:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07
    db $08,$09,$0A,$0B,$0C,$0D,$0E,$0F,$10,$11,$00,$00,$00,$00,$00,$00
    db $00,$00,$00,$01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$0C,$0D
    db $0E,$0F,$10,$11,$00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03
    db $04,$05,$06,$07,$08,$09,$0A,$0B,$05,$0C,$0D,$0E,$0F,$10,$00,$00
    db $00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07,$08,$09
    db $0A,$0B,$0C,$0D,$0E,$0F,$0F,$10,$00,$00,$00,$00,$00,$00,$00,$00
    db $00,$01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$05,$0C,$0D,$0E
    db $0F,$10,$00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05
    db $06,$07,$08,$09,$0A,$0B,$0C,$0D,$0E,$0F,$10,$11


InitWrapperChangeAnimationFromStart:
    PHB
    PHK
    PLB

    STA !AnimationIndex,x
    JSR CalculateAnimationOffset

    SEP #$20
    LDA #$00
    JSR ApplyAnimationPose
    PLB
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

AnimationStarts:
    dw .Open0-NextPoses
    dw .Close1-NextPoses
    dw .Run2-NextPoses
    dw .Flip3-NextPoses
    dw .Death4-NextPoses
NextPoses:
.Open0
    db $01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$0B
.Close1
    db $01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$0B
.Run2
    db $01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$00
.Flip3
    db $01,$02,$03,$03
.Death4
    db $00
Poses:
.Open0
    db $00,$01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B
.Close1
    db $0B,$0A,$09,$08,$07,$06,$05,$04,$03,$02,$01,$00
.Run2
    db $0C,$0D,$0E,$0F,$10,$11,$12,$13,$14,$15,$16
.Flip3
    db $17,$18,$18,$17
.Death4
    db $19
Times:
.Open0
    db $04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04
.Close1
    db $04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04
.Run2
    db $04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04
.Flip3
    db $04,$04,$04,$04
.Death4
    db $04
Flips:
.Open0
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
.Close1
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
.Run2
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
.Flip3
    db $00,$00,$01,$01
.Death4
    db $00
