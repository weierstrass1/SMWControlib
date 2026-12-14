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

!KlobberHeadHash = !SpriteMiscTable13
!KlobberFrontHash = !SpriteMiscTable14
!KlobberBackHash = !SpriteMiscTable15
!KlobberBarrelHash0 = !SpriteMiscTable16
!KlobberBarrelHash1 = !SpriteMiscTable17
!KlobberBarrelHash2 = !SpriteMiscTable18
!KlobberBarrelHash3 = !SpriteMiscTable19
!KlobberSectionPose = !SpriteMiscTable20
!KlobberSectionLast = !SpriteMiscTable21
!KlobberFrontPalette = !SpriteMiscTable22
!KlobberFrontPaletteVersion = !SpriteMiscTable23
!KlobberBarrelPalette = !SpriteMiscTable24
!KlobberBarrelPaletteVersion = !SpriteMiscTable25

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
    STA !KlobberHeadHash,x
    STA !KlobberFrontHash,x
    STA !KlobberBackHash,x
    STA !KlobberBarrelHash0,x
    STA !KlobberBarrelHash1,x
    STA !KlobberBarrelHash2,x
    STA !KlobberBarrelHash3,x
    STA !LastPoseIndex,x
    STA !Palette,x
    STA !LastVersion,x
    STA !KlobberFrontPalette,x
    STA !KlobberFrontPaletteVersion,x
    STA !KlobberBarrelPalette,x
    STA !KlobberBarrelPaletteVersion,x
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
    STA !LastPoseIndex,x
    STA !KlobberHeadHash,x
    STA !KlobberFrontHash,x
    STA !KlobberBackHash,x
    STA !KlobberBarrelHash0,x
    STA !KlobberBarrelHash1,x
    STA !KlobberBarrelHash2,x
    STA !KlobberBarrelHash3,x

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
    JSR LoadHeadPalette
    BCC .Return
    JSR LoadFrontPalette
    BCC .Return

    LDA !Version,x
    BEQ .Normal
    CMP #!KlobberDeathVersion
    BEQ .Normal
    SEC
.Return
RTS
.Normal
    JMP LoadBarrelPalette

LoadHeadPalette:
    REP #$20
    LDA.w #!HeadPaletteTableOffset
    !PaletteAssignment
RTS

LoadFrontPalette:
    REP #$20
    LDA.w #!FrontFootPaletteTableOffset
    JSL AssignFrontPalette
RTS

AssignFrontPalette:
    %PaletteAssignment(1, "!KlobberFrontPalette,x", "!PaletteAssignmentOption,x", "!PaletteOption,x", "!Version,x", "!KlobberFrontPaletteVersion,x", #$FE, "!CustomSpriteNumber,x")

LoadBarrelPalette:
    REP #$20
    LDA.w #!NormalBarrelPaletteTableOffset
    JSL AssignBarrelPalette
RTS

AssignBarrelPalette:
    %PaletteAssignment(1, "!KlobberBarrelPalette,x", "!PaletteAssignmentOption,x", "!PaletteOption,x", "!Version,x", "!KlobberBarrelPaletteVersion,x", #$FE, "!CustomSpriteNumber,x")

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
    LDA !KlobberHeadHash,x
    PHA
    JSR LoadHead
    BCC .Restore0
    LDA !KlobberFrontHash,x
    PHA
    JSR LoadFront
    BCC .Restore1
    LDA !KlobberBackHash,x
    PHA
    JSR LoadBack
    BCC .Restore2
    LDA !KlobberBarrelHash0,x
    PHA
    LDA !KlobberBarrelHash1,x
    PHA
    LDA !KlobberBarrelHash2,x
    PHA
    LDA !KlobberBarrelHash3,x
    PHA
    JSR LoadBarrel
    BCC .RestoreBarrel

    REP #$21
    TSC
    ADC.w #$0007
    TCS
    SEP #$20
    LDA !PoseIndex,x
    STA !LastPoseIndex,x
    BRA .UseLast

.RestoreBarrel
    PLA
    STA !KlobberBarrelHash3,x
    PLA
    STA !KlobberBarrelHash2,x
    PLA
    STA !KlobberBarrelHash1,x
    PLA
    STA !KlobberBarrelHash0,x
.Restore2
    PLA
    STA !KlobberBackHash,x
.Restore1
    PLA
    STA !KlobberFrontHash,x
.Restore0
    PLA
    STA !KlobberHeadHash,x
    JMP .UseLast

UpdateSectionTimers:
    LDA !KlobberHeadHash,x
    JSR TouchHash
    LDA !KlobberFrontHash,x
    JSR TouchHash
    LDA !KlobberBackHash,x
    JSR TouchHash
    LDA !KlobberBarrelHash0,x
    JSR TouchHash
    LDA !KlobberBarrelHash1,x
    JSR TouchHash
    LDA !KlobberBarrelHash2,x
    JSR TouchHash
    LDA !KlobberBarrelHash3,x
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
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberHeadHash,x", $00, $00, $00)
RTS

LoadFront:
    LDA !PoseIndex,x
    TAY
    LDA FrontPoses,y
    CMP #$FF
    BNE +
    STA !KlobberFrontHash,x
    SEC
RTS
+
    TAY
    LDA FrontGraphics,y
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDFrontFoot000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberFrontHash,x", $00, $00, $00)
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
    %Draw(1, 1, "!KlobberFrontHash,x", "!LastFlip,x", "!KlobberFrontPalette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
.Return
RTS

LoadBack:
    LDA !PoseIndex,x
    TAY
    LDA BackPoses,y
    CMP #$FF
    BNE +
    STA !KlobberBackHash,x
    SEC
RTS
+
    TAY
    LDA BackGraphics,y
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDBackFoot000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBackHash,x", $00, $00, $00)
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
    %Draw(1, 1, "!KlobberBackHash,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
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
    %Draw(1, 1, "!KlobberHeadHash,x", "!LastFlip,x", "!Palette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")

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
    LDA !Version,x
    ASL A
    TAX
    JMP (LoadBarrelPointers,x)
LoadBarrelPointers:
    dw LoadNormalBarrel,LoadWeakBarrel,LoadSkullBarrel,LoadSteelBarrel,LoadOilBarrel,LoadTNTBarrel,LoadNormalBarrel

DrawBarrel:
    LDA !Version,x
    ASL A
    TAX
    JMP (DrawBarrelPointers,x)
DrawBarrelPointers:
    dw DrawNormalBarrel,DrawWeakBarrel,DrawSkullBarrel,DrawSteelBarrel,DrawOilBarrel,DrawTNTBarrel,DrawNormalBarrel

LoadNormalBarrel:
    LDX !SpriteIndex
    LDA !PoseIndex,x
    TAY
    LDA NormalBarrelPoses,y
    STA !KlobberSectionPose,x
    LDA !LastPoseIndex,x
    CMP #$FF
    BEQ +
    TAY
    LDA NormalBarrelPoses,y
+
    STA !KlobberSectionLast,x
    JMP NormalBarrelLoadSection0

DrawNormalBarrel:
    LDX !SpriteIndex
    LDA !LastPoseIndex,x
    TAY
    LDA NormalBarrelPoses,y
    STA !KlobberSectionLast,x
    JMP NormalBarrelDraw

NormalBarrelPoses:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07
    db $08,$09,$0A,$0B,$0C,$0D,$0E,$0F,$10,$11

NormalBarrelLoadSection0:
    LDA !KlobberSectionPose,x
    TAY
    LDA NormalBarrelSection0Graphics,y
    STA $8A
    LDA !KlobberBarrelHash0,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA NormalBarrelSection0Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDNormalBarrel000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash0,x", $00, $00, $00)
RTS

NormalBarrelSection0Graphics:
    db $00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$0C
    db $0D,$00

NormalBarrelDraw:
    LDA !KlobberSectionLast,x
    TAY
    LDA NormalBarrelDrawOrder0Offsets0,y
    JSR NormalBarrelDrawSection0
RTS

NormalBarrelDrawOrder0Offsets0:
    db $00,$01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$0C,$0D,$0E,$0F
    db $10,$11

NormalBarrelDrawSection0:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDNormalBarrel_Frame0
    %Draw(0, 1, "!KlobberBarrelHash0,x", "!LastFlip,x", "!KlobberBarrelPalette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

LoadWeakBarrel:
    LDX !SpriteIndex
    LDA !PoseIndex,x
    TAY
    LDA WeakBarrelPoses,y
    STA !KlobberSectionPose,x
    LDA !LastPoseIndex,x
    CMP #$FF
    BEQ +
    TAY
    LDA WeakBarrelPoses,y
+
    STA !KlobberSectionLast,x
    JSR WeakBarrelLoadSection0
    BCC .Return
    JMP WeakBarrelLoadSection1
.Return
RTS

DrawWeakBarrel:
    LDX !SpriteIndex
    LDA !LastPoseIndex,x
    TAY
    LDA WeakBarrelPoses,y
    STA !KlobberSectionLast,x
    JMP WeakBarrelDraw

WeakBarrelPoses:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07
    db $08,$09,$0A,$0B,$0C,$0D,$0E,$0F,$10,$11

WeakBarrelLoadSection0:
    LDA !KlobberSectionPose,x
    TAY
    LDA WeakBarrelSection0Graphics,y
    STA $8A
    LDA !KlobberBarrelHash0,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelSection0Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDWeakBarrel000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash0,x", $00, $00, $00)
RTS

WeakBarrelSection0Graphics:
    db $00,$00,$00,$00,$01,$01,$00,$02,$02,$02,$00,$00,$01,$03,$03,$00
    db $00,$00

WeakBarrelLoadSection1:
    LDA !KlobberSectionPose,x
    TAY
    LDA WeakBarrelSection1Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash1,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash1,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelSection1Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDWeakBarrel004
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash1,x", $00, $00, $00)
RTS

WeakBarrelSection1Graphics:
    db $FF,$FF,$FF,$FF,$FF,$FF,$FF,$00,$01,$00,$FF,$FF,$FF,$FF,$FF,$FF
    db $FF,$FF

WeakBarrelDraw:
    REP #$30
    LDA !KlobberSectionLast,x
    AND.w #$00FF
    ASL A
    TAX
    SEP #$20
    JMP (WeakBarrelDrawOrderPointers,x)

WeakBarrelDrawOrderPointers:
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder1
    dw WeakBarrelDrawOrder1
    dw WeakBarrelDrawOrder1
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0
    dw WeakBarrelDrawOrder0

WeakBarrelDrawOrder0:
    SEP #$10
    LDX !SpriteIndex
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder0Offsets0,y
    JSR WeakBarrelDrawSection0
RTS

WeakBarrelDrawOrder0Offsets0:
    db $00,$01,$02,$03,$04,$05,$06,$00,$00,$00,$0D,$0E,$0F,$10,$11,$12
    db $13,$14

WeakBarrelDrawOrder1:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder1Offsets3,y
    JSR WeakBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder1Offsets2,y
    JSR WeakBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder1Offsets1,y
    JSR WeakBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder1Offsets0,y
    JSR WeakBarrelDrawSection0
else
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder1Offsets0,y
    JSR WeakBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder1Offsets1,y
    JSR WeakBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder1Offsets2,y
    JSR WeakBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA WeakBarrelDrawOrder1Offsets3,y
    JSR WeakBarrelDrawSection1
endif
RTS

WeakBarrelDrawOrder1Offsets0:
    db $00,$00,$00,$00,$00,$00,$00,$07,$09,$0B,$00,$00,$00,$00,$00,$00
    db $00,$00

WeakBarrelDrawOrder1Offsets1:
    db $00,$00,$00,$00,$00,$00,$00,$00,$02,$04,$00,$00,$00,$00,$00,$00
    db $00,$00

WeakBarrelDrawOrder1Offsets2:
    db $00,$00,$00,$00,$00,$00,$00,$08,$0A,$0C,$00,$00,$00,$00,$00,$00
    db $00,$00

WeakBarrelDrawOrder1Offsets3:
    db $00,$00,$00,$00,$00,$00,$00,$01,$03,$05,$00,$00,$00,$00,$00,$00
    db $00,$00

WeakBarrelDrawSection0:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDWeakBarrel_Frame0
    %Draw(0, 1, "!KlobberBarrelHash0,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

WeakBarrelDrawSection1:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDWeakBarrel_Frame21
    %Draw(0, 1, "!KlobberBarrelHash1,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

LoadSkullBarrel:
    LDX !SpriteIndex
    LDA !PoseIndex,x
    TAY
    LDA SkullBarrelPoses,y
    STA !KlobberSectionPose,x
    LDA !LastPoseIndex,x
    CMP #$FF
    BEQ +
    TAY
    LDA SkullBarrelPoses,y
+
    STA !KlobberSectionLast,x
    JSR SkullBarrelLoadSection0
    BCC .Return
    JSR SkullBarrelLoadSection1
    BCC .Return
    JMP SkullBarrelLoadSection2
.Return
RTS

DrawSkullBarrel:
    LDX !SpriteIndex
    LDA !LastPoseIndex,x
    TAY
    LDA SkullBarrelPoses,y
    STA !KlobberSectionLast,x
    JMP SkullBarrelDraw

SkullBarrelPoses:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07
    db $08,$09,$0A,$0B,$05,$0C,$0D,$0E,$0F,$10

SkullBarrelLoadSection0:
    LDA !KlobberSectionPose,x
    TAY
    LDA SkullBarrelSection0Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash0,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash0,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelSection0Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDSkullBarrel000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash0,x", $00, $00, $00)
RTS

SkullBarrelSection0Graphics:
    db $00,$00,$00,$00,$01,$01,$00,$02,$FF,$03,$02,$00,$FF,$FF,$00,$00
    db $00

SkullBarrelLoadSection1:
    LDA !KlobberSectionPose,x
    TAY
    LDA SkullBarrelSection1Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash1,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash1,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelSection1Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDSkullBarrel004
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash1,x", $00, $00, $00)
RTS

SkullBarrelSection1Graphics:
    db $00,$00,$00,$00,$00,$00,$00,$01,$00,$01,$01,$00,$FF,$FF,$00,$00
    db $00

SkullBarrelLoadSection2:
    LDA !KlobberSectionPose,x
    TAY
    LDA SkullBarrelSection2Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash2,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash2,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelSection2Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDSkullBarrel006
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash2,x", $00, $00, $00)
RTS

SkullBarrelSection2Graphics:
    db $00,$00,$00,$00,$FF,$FF,$00,$00,$FF,$00,$00,$00,$00,$00,$00,$00
    db $00

SkullBarrelDraw:
    REP #$30
    LDA !KlobberSectionLast,x
    AND.w #$00FF
    ASL A
    TAX
    SEP #$20
    JMP (SkullBarrelDrawOrderPointers,x)

SkullBarrelDrawOrderPointers:
    dw SkullBarrelDrawOrder0
    dw SkullBarrelDrawOrder0
    dw SkullBarrelDrawOrder0
    dw SkullBarrelDrawOrder0
    dw SkullBarrelDrawOrder1
    dw SkullBarrelDrawOrder1
    dw SkullBarrelDrawOrder0
    dw SkullBarrelDrawOrder2
    dw SkullBarrelDrawOrder3
    dw SkullBarrelDrawOrder4
    dw SkullBarrelDrawOrder2
    dw SkullBarrelDrawOrder0
    dw SkullBarrelDrawOrder5
    dw SkullBarrelDrawOrder5
    dw SkullBarrelDrawOrder0
    dw SkullBarrelDrawOrder0
    dw SkullBarrelDrawOrder0

SkullBarrelDrawOrder0:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets4,y
    JSR SkullBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets3,y
    JSR SkullBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets2,y
    JSR SkullBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets1,y
    JSR SkullBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets0,y
    JSR SkullBarrelDrawSection0
else
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets0,y
    JSR SkullBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets1,y
    JSR SkullBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets2,y
    JSR SkullBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets3,y
    JSR SkullBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder0Offsets4,y
    JSR SkullBarrelDrawSection0
endif
RTS

SkullBarrelDrawOrder0Offsets0:
    db $00,$03,$06,$09,$00,$00,$10,$00,$00,$00,$00,$16,$00,$00,$19,$1C
    db $1F

SkullBarrelDrawOrder0Offsets1:
    db $00,$01,$02,$03,$00,$00,$04,$00,$00,$00,$00,$08,$00,$00,$0B,$0C
    db $0D

SkullBarrelDrawOrder0Offsets2:
    db $01,$04,$07,$0A,$00,$00,$11,$00,$00,$00,$00,$17,$00,$00,$1A,$1D
    db $20

SkullBarrelDrawOrder0Offsets3:
    db $00,$01,$02,$03,$00,$00,$06,$00,$00,$00,$00,$10,$00,$00,$11,$12
    db $13

SkullBarrelDrawOrder0Offsets4:
    db $02,$05,$08,$0B,$00,$00,$12,$00,$00,$00,$00,$18,$00,$00,$1B,$1E
    db $21

SkullBarrelDrawOrder1:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder1Offsets2,y
    JSR SkullBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder1Offsets1,y
    JSR SkullBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder1Offsets0,y
    JSR SkullBarrelDrawSection0
else
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder1Offsets0,y
    JSR SkullBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder1Offsets1,y
    JSR SkullBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder1Offsets2,y
    JSR SkullBarrelDrawSection0
endif
RTS

SkullBarrelDrawOrder1Offsets0:
    db $00,$00,$00,$00,$0C,$0E,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

SkullBarrelDrawOrder1Offsets1:
    db $00,$00,$00,$00,$04,$05,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

SkullBarrelDrawOrder1Offsets2:
    db $00,$00,$00,$00,$0D,$0F,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

SkullBarrelDrawOrder2:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets4,y
    JSR SkullBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets3,y
    JSR SkullBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets2,y
    JSR SkullBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets1,y
    JSR SkullBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets0,y
    JSR SkullBarrelDrawSection1
else
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets0,y
    JSR SkullBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets1,y
    JSR SkullBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets2,y
    JSR SkullBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets3,y
    JSR SkullBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder2Offsets4,y
    JSR SkullBarrelDrawSection1
endif
RTS

SkullBarrelDrawOrder2Offsets0:
    db $00,$00,$00,$00,$00,$00,$00,$07,$00,$00,$0D,$00,$00,$00,$00,$00
    db $00

SkullBarrelDrawOrder2Offsets1:
    db $00,$00,$00,$00,$00,$00,$00,$05,$00,$00,$07,$00,$00,$00,$00,$00
    db $00

SkullBarrelDrawOrder2Offsets2:
    db $00,$00,$00,$00,$00,$00,$00,$08,$00,$00,$0E,$00,$00,$00,$00,$00
    db $00

SkullBarrelDrawOrder2Offsets3:
    db $00,$00,$00,$00,$00,$00,$00,$13,$00,$00,$15,$00,$00,$00,$00,$00
    db $00

SkullBarrelDrawOrder2Offsets4:
    db $00,$00,$00,$00,$00,$00,$00,$09,$00,$00,$0F,$00,$00,$00,$00,$00
    db $00

SkullBarrelDrawOrder3:
    SEP #$10
    LDX !SpriteIndex
    LDA.b #$0A
    JSR SkullBarrelDrawSection1
RTS

SkullBarrelDrawOrder4:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA.b #$0C
    JSR SkullBarrelDrawSection1
    LDA.b #$14
    JSR SkullBarrelDrawSection0
    LDA.b #$06
    JSR SkullBarrelDrawSection2
    LDA.b #$0B
    JSR SkullBarrelDrawSection1
else
    LDA.b #$0B
    JSR SkullBarrelDrawSection1
    LDA.b #$06
    JSR SkullBarrelDrawSection2
    LDA.b #$14
    JSR SkullBarrelDrawSection0
    LDA.b #$0C
    JSR SkullBarrelDrawSection1
endif
RTS

SkullBarrelDrawOrder5:
    SEP #$10
    LDX !SpriteIndex
    LDA !KlobberSectionLast,x
    TAY
    LDA SkullBarrelDrawOrder5Offsets0,y
    JSR SkullBarrelDrawSection2
RTS

SkullBarrelDrawOrder5Offsets0:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$09,$0A,$00,$00
    db $00

SkullBarrelDrawSection0:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDSkullBarrel_Frame0
    %Draw(0, 1, "!KlobberBarrelHash0,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

SkullBarrelDrawSection1:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDSkullBarrel_Frame34
    %Draw(0, 1, "!KlobberBarrelHash1,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

SkullBarrelDrawSection2:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDSkullBarrel_Frame54
    %Draw(0, 1, "!KlobberBarrelHash2,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

LoadSteelBarrel:
    LDX !SpriteIndex
    LDA !PoseIndex,x
    TAY
    LDA SteelBarrelPoses,y
    STA !KlobberSectionPose,x
    LDA !LastPoseIndex,x
    CMP #$FF
    BEQ +
    TAY
    LDA SteelBarrelPoses,y
+
    STA !KlobberSectionLast,x
    JSR SteelBarrelLoadSection0
    BCC .Return
    JSR SteelBarrelLoadSection1
    BCC .Return
    JMP SteelBarrelLoadSection2
.Return
RTS

DrawSteelBarrel:
    LDX !SpriteIndex
    LDA !LastPoseIndex,x
    TAY
    LDA SteelBarrelPoses,y
    STA !KlobberSectionLast,x
    JMP SteelBarrelDraw

SteelBarrelPoses:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07
    db $08,$09,$0A,$0B,$0C,$0D,$0E,$0F,$0F,$10

SteelBarrelLoadSection0:
    LDA !KlobberSectionPose,x
    TAY
    LDA SteelBarrelSection0Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash0,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash0,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelSection0Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDSteelBarrel000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash0,x", $00, $00, $00)
RTS

SteelBarrelSection0Graphics:
    db $00,$00,$00,$00,$FF,$01,$00,$02,$FF,$02,$00,$00,$FF,$FF,$FF,$00
    db $00

SteelBarrelLoadSection1:
    LDA !KlobberSectionPose,x
    TAY
    LDA SteelBarrelSection1Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash1,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash1,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelSection1Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDSteelBarrel003
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash1,x", $00, $00, $00)
RTS

SteelBarrelSection1Graphics:
    db $00,$00,$00,$00,$FF,$00,$00,$00,$00,$00,$00,$00,$FF,$FF,$FF,$00
    db $00

SteelBarrelLoadSection2:
    LDA !KlobberSectionPose,x
    TAY
    LDA SteelBarrelSection2Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash2,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash2,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelSection2Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDSteelBarrel004
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash2,x", $00, $00, $00)
RTS

SteelBarrelSection2Graphics:
    db $00,$00,$00,$00,$00,$00,$00,$FF,$FF,$FF,$00,$00,$00,$00,$00,$00
    db $00

SteelBarrelDraw:
    REP #$30
    LDA !KlobberSectionLast,x
    AND.w #$00FF
    ASL A
    TAX
    SEP #$20
    JMP (SteelBarrelDrawOrderPointers,x)

SteelBarrelDrawOrderPointers:
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder1
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder2
    dw SteelBarrelDrawOrder3
    dw SteelBarrelDrawOrder2
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder1
    dw SteelBarrelDrawOrder1
    dw SteelBarrelDrawOrder1
    dw SteelBarrelDrawOrder0
    dw SteelBarrelDrawOrder0

SteelBarrelDrawOrder0:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder0Offsets3,y
    JSR SteelBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder0Offsets2,y
    JSR SteelBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder0Offsets1,y
    JSR SteelBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder0Offsets0,y
    JSR SteelBarrelDrawSection0
else
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder0Offsets0,y
    JSR SteelBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder0Offsets1,y
    JSR SteelBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder0Offsets2,y
    JSR SteelBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder0Offsets3,y
    JSR SteelBarrelDrawSection1
endif
RTS

SteelBarrelDrawOrder0Offsets0:
    db $00,$02,$04,$06,$00,$08,$0A,$00,$00,$00,$0E,$10,$00,$00,$00,$12
    db $14

SteelBarrelDrawOrder0Offsets1:
    db $00,$01,$02,$03,$00,$05,$06,$00,$00,$00,$07,$08,$00,$00,$00,$0C
    db $0D

SteelBarrelDrawOrder0Offsets2:
    db $01,$03,$05,$07,$00,$09,$0B,$00,$00,$00,$0F,$11,$00,$00,$00,$13
    db $15

SteelBarrelDrawOrder0Offsets3:
    db $00,$01,$02,$03,$00,$04,$05,$00,$00,$00,$08,$09,$00,$00,$00,$0A
    db $0B

SteelBarrelDrawOrder1:
    SEP #$10
    LDX !SpriteIndex
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder1Offsets0,y
    JSR SteelBarrelDrawSection2
RTS

SteelBarrelDrawOrder1Offsets0:
    db $00,$00,$00,$00,$04,$00,$00,$00,$00,$00,$00,$00,$09,$0A,$0B,$00
    db $00

SteelBarrelDrawOrder2:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder2Offsets1,y
    JSR SteelBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder2Offsets0,y
    JSR SteelBarrelDrawSection0
else
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder2Offsets0,y
    JSR SteelBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA SteelBarrelDrawOrder2Offsets1,y
    JSR SteelBarrelDrawSection1
endif
RTS

SteelBarrelDrawOrder2Offsets0:
    db $00,$00,$00,$00,$00,$00,$00,$0C,$00,$0D,$00,$00,$00,$00,$00,$00
    db $00

SteelBarrelDrawOrder2Offsets1:
    db $00,$00,$00,$00,$00,$00,$00,$06,$00,$02,$00,$00,$00,$00,$00,$00
    db $00

SteelBarrelDrawOrder3:
    SEP #$10
    LDX !SpriteIndex
    LDA.b #$07
    JSR SteelBarrelDrawSection1
RTS

SteelBarrelDrawSection0:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDSteelBarrel_Frame0
    %Draw(0, 1, "!KlobberBarrelHash0,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

SteelBarrelDrawSection1:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDSteelBarrel_Frame22
    %Draw(0, 1, "!KlobberBarrelHash1,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

SteelBarrelDrawSection2:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDSteelBarrel_Frame34
    %Draw(0, 1, "!KlobberBarrelHash2,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

LoadOilBarrel:
    LDX !SpriteIndex
    LDA !PoseIndex,x
    TAY
    LDA OilBarrelPoses,y
    STA !KlobberSectionPose,x
    LDA !LastPoseIndex,x
    CMP #$FF
    BEQ +
    TAY
    LDA OilBarrelPoses,y
+
    STA !KlobberSectionLast,x
    JSR OilBarrelLoadSection0
    BCC .Return
    JSR OilBarrelLoadSection1
    BCC .Return
    JSR OilBarrelLoadSection2
    BCC .Return
    JMP OilBarrelLoadSection3
.Return
RTS

DrawOilBarrel:
    LDX !SpriteIndex
    LDA !LastPoseIndex,x
    TAY
    LDA OilBarrelPoses,y
    STA !KlobberSectionLast,x
    JMP OilBarrelDraw

OilBarrelPoses:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07
    db $08,$09,$0A,$0B,$05,$0C,$0D,$0E,$0F,$10

OilBarrelLoadSection0:
    LDA !KlobberSectionPose,x
    TAY
    LDA OilBarrelSection0Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash0,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash0,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelSection0Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDOilBarrel000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash0,x", $00, $00, $00)
RTS

OilBarrelSection0Graphics:
    db $FF,$FF,$FF,$FF,$00,$00,$01,$02,$FF,$FF,$FF,$FF,$FF,$FF,$FF,$FF
    db $FF

OilBarrelLoadSection1:
    LDA !KlobberSectionPose,x
    TAY
    LDA OilBarrelSection1Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash1,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash1,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelSection1Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDOilBarrel003
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash1,x", $00, $00, $00)
RTS

OilBarrelSection1Graphics:
    db $00,$00,$00,$00,$01,$01,$00,$01,$01,$00,$00,$00,$FF,$FF,$00,$00
    db $00

OilBarrelLoadSection2:
    LDA !KlobberSectionPose,x
    TAY
    LDA OilBarrelSection2Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash2,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash2,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelSection2Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDOilBarrel005
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash2,x", $00, $00, $00)
RTS

OilBarrelSection2Graphics:
    db $00,$00,$00,$00,$00,$00,$FF,$FF,$FF,$FF,$FF,$00,$00,$00,$00,$00
    db $00

OilBarrelLoadSection3:
    LDA !KlobberSectionPose,x
    TAY
    LDA OilBarrelSection3Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash3,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash3,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelSection3Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDOilBarrel006
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash3,x", $00, $00, $00)
RTS

OilBarrelSection3Graphics:
    db $00,$00,$00,$00,$00,$00,$00,$FF,$FF,$FF,$FF,$00,$FF,$FF,$00,$00
    db $00

OilBarrelDraw:
    REP #$30
    LDA !KlobberSectionLast,x
    AND.w #$00FF
    ASL A
    TAX
    SEP #$20
    JMP (OilBarrelDrawOrderPointers,x)

OilBarrelDrawOrderPointers:
    dw OilBarrelDrawOrder0
    dw OilBarrelDrawOrder0
    dw OilBarrelDrawOrder0
    dw OilBarrelDrawOrder0
    dw OilBarrelDrawOrder1
    dw OilBarrelDrawOrder1
    dw OilBarrelDrawOrder2
    dw OilBarrelDrawOrder3
    dw OilBarrelDrawOrder4
    dw OilBarrelDrawOrder4
    dw OilBarrelDrawOrder4
    dw OilBarrelDrawOrder0
    dw OilBarrelDrawOrder5
    dw OilBarrelDrawOrder5
    dw OilBarrelDrawOrder0
    dw OilBarrelDrawOrder0
    dw OilBarrelDrawOrder0

OilBarrelDrawOrder0:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets4,y
    JSR OilBarrelDrawSection3
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets3,y
    JSR OilBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets2,y
    JSR OilBarrelDrawSection3
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets1,y
    JSR OilBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets0,y
    JSR OilBarrelDrawSection3
else
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets0,y
    JSR OilBarrelDrawSection3
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets1,y
    JSR OilBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets2,y
    JSR OilBarrelDrawSection3
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets3,y
    JSR OilBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder0Offsets4,y
    JSR OilBarrelDrawSection3
endif
RTS

OilBarrelDrawOrder0Offsets0:
    db $00,$03,$06,$09,$00,$00,$00,$00,$00,$00,$00,$10,$00,$00,$13,$16
    db $19

OilBarrelDrawOrder0Offsets1:
    db $00,$01,$02,$03,$00,$00,$00,$00,$00,$00,$00,$0B,$00,$00,$0C,$0D
    db $0E

OilBarrelDrawOrder0Offsets2:
    db $01,$04,$07,$0A,$00,$00,$00,$00,$00,$00,$00,$11,$00,$00,$14,$17
    db $1A

OilBarrelDrawOrder0Offsets3:
    db $00,$01,$02,$03,$00,$00,$00,$00,$00,$00,$00,$06,$00,$00,$09,$0A
    db $0B

OilBarrelDrawOrder0Offsets4:
    db $02,$05,$08,$0B,$00,$00,$00,$00,$00,$00,$00,$12,$00,$00,$15,$18
    db $1B

OilBarrelDrawOrder1:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets5,y
    JSR OilBarrelDrawSection2
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets4,y
    JSR OilBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets3,y
    JSR OilBarrelDrawSection3
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets2,y
    JSR OilBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets1,y
    JSR OilBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets0,y
    JSR OilBarrelDrawSection0
else
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets0,y
    JSR OilBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets1,y
    JSR OilBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets2,y
    JSR OilBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets3,y
    JSR OilBarrelDrawSection3
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets4,y
    JSR OilBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder1Offsets5,y
    JSR OilBarrelDrawSection2
endif
RTS

OilBarrelDrawOrder1Offsets0:
    db $00,$00,$00,$00,$00,$03,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

OilBarrelDrawOrder1Offsets1:
    db $00,$00,$00,$00,$04,$05,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

OilBarrelDrawOrder1Offsets2:
    db $00,$00,$00,$00,$01,$04,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

OilBarrelDrawOrder1Offsets3:
    db $00,$00,$00,$00,$0C,$0D,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

OilBarrelDrawOrder1Offsets4:
    db $00,$00,$00,$00,$02,$05,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

OilBarrelDrawOrder1Offsets5:
    db $00,$00,$00,$00,$04,$05,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00

OilBarrelDrawOrder2:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA.b #$06
    JSR OilBarrelDrawSection0
    LDA.b #$0F
    JSR OilBarrelDrawSection3
    LDA.b #$06
    JSR OilBarrelDrawSection1
    LDA.b #$0E
    JSR OilBarrelDrawSection3
else
    LDA.b #$0E
    JSR OilBarrelDrawSection3
    LDA.b #$06
    JSR OilBarrelDrawSection1
    LDA.b #$0F
    JSR OilBarrelDrawSection3
    LDA.b #$06
    JSR OilBarrelDrawSection0
endif
RTS

OilBarrelDrawOrder3:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA.b #$07
    JSR OilBarrelDrawSection1
    LDA.b #$07
    JSR OilBarrelDrawSection0
else
    LDA.b #$07
    JSR OilBarrelDrawSection0
    LDA.b #$07
    JSR OilBarrelDrawSection1
endif
RTS

OilBarrelDrawOrder4:
    SEP #$10
    LDX !SpriteIndex
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder4Offsets0,y
    JSR OilBarrelDrawSection1
RTS

OilBarrelDrawOrder4Offsets0:
    db $00,$00,$00,$00,$00,$00,$00,$00,$08,$09,$0A,$00,$00,$00,$00,$00
    db $00

OilBarrelDrawOrder5:
    SEP #$10
    LDX !SpriteIndex
    LDA !KlobberSectionLast,x
    TAY
    LDA OilBarrelDrawOrder5Offsets0,y
    JSR OilBarrelDrawSection2
RTS

OilBarrelDrawOrder5Offsets0:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$07,$08,$00,$00
    db $00

OilBarrelDrawSection0:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDOilBarrel_Frame0
    %Draw(0, 1, "!KlobberBarrelHash0,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

OilBarrelDrawSection1:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDOilBarrel_Frame8
    %Draw(0, 1, "!KlobberBarrelHash1,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

OilBarrelDrawSection2:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDOilBarrel_Frame23
    %Draw(0, 1, "!KlobberBarrelHash2,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

OilBarrelDrawSection3:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDOilBarrel_Frame35
    %Draw(0, 1, "!KlobberBarrelHash3,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

LoadTNTBarrel:
    LDX !SpriteIndex
    LDA !PoseIndex,x
    TAY
    LDA TNTBarrelPoses,y
    STA !KlobberSectionPose,x
    LDA !LastPoseIndex,x
    CMP #$FF
    BEQ +
    TAY
    LDA TNTBarrelPoses,y
+
    STA !KlobberSectionLast,x
    JSR TNTBarrelLoadSection0
    BCC .Return
    JMP TNTBarrelLoadSection1
.Return
RTS

DrawTNTBarrel:
    LDX !SpriteIndex
    LDA !LastPoseIndex,x
    TAY
    LDA TNTBarrelPoses,y
    STA !KlobberSectionLast,x
    JMP TNTBarrelDraw

TNTBarrelPoses:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07
    db $08,$09,$0A,$0B,$0C,$0D,$0E,$0F,$10,$11

TNTBarrelLoadSection0:
    LDA !KlobberSectionPose,x
    TAY
    LDA TNTBarrelSection0Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash0,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash0,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA TNTBarrelSection0Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDTNTBarrel000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash0,x", $00, $00, $00)
RTS

TNTBarrelSection0Graphics:
    db $00,$00,$00,$00,$01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$00
    db $00,$FF

TNTBarrelLoadSection1:
    LDA !KlobberSectionPose,x
    TAY
    LDA TNTBarrelSection1Graphics,y
    CMP #$FF
    BNE +
    STA !KlobberBarrelHash1,x
    SEC
RTS
+
    STA $8A
    LDA !KlobberBarrelHash1,x
    CMP #$FF
    BEQ .Request
    LDA !KlobberSectionLast,x
    TAY
    LDA TNTBarrelSection1Graphics,y
    CMP $8A
    BNE .Request
    SEC
RTS
.Request
    LDA $8A
    REP #$21
    AND.w #$00FF
    ADC.w #!DynamicPoseIDTNTBarrel012
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!KlobberBarrelHash1,x", $00, $00, $00)
RTS

TNTBarrelSection1Graphics:
    db $FF,$FF,$FF,$FF,$FF,$00,$FF,$FF,$FF,$FF,$FF,$00,$FF,$FF,$FF,$FF
    db $FF,$00

TNTBarrelDraw:
    REP #$30
    LDA !KlobberSectionLast,x
    AND.w #$00FF
    ASL A
    TAX
    SEP #$20
    JMP (TNTBarrelDrawOrderPointers,x)

TNTBarrelDrawOrderPointers:
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder1
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder1
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder0
    dw TNTBarrelDrawOrder2

TNTBarrelDrawOrder0:
    SEP #$10
    LDX !SpriteIndex
    LDA !KlobberSectionLast,x
    TAY
    LDA TNTBarrelDrawOrder0Offsets0,y
    JSR TNTBarrelDrawSection0
RTS

TNTBarrelDrawOrder0Offsets0:
    db $00,$01,$02,$03,$04,$00,$06,$07,$08,$09,$0A,$00,$0C,$0D,$0E,$0F
    db $10,$00

TNTBarrelDrawOrder1:
    SEP #$10
    LDX !SpriteIndex
if !sa1
    LDA !KlobberSectionLast,x
    TAY
    LDA TNTBarrelDrawOrder1Offsets1,y
    JSR TNTBarrelDrawSection0
    LDA !KlobberSectionLast,x
    TAY
    LDA TNTBarrelDrawOrder1Offsets0,y
    JSR TNTBarrelDrawSection1
else
    LDA !KlobberSectionLast,x
    TAY
    LDA TNTBarrelDrawOrder1Offsets0,y
    JSR TNTBarrelDrawSection1
    LDA !KlobberSectionLast,x
    TAY
    LDA TNTBarrelDrawOrder1Offsets1,y
    JSR TNTBarrelDrawSection0
endif
RTS

TNTBarrelDrawOrder1Offsets0:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$01,$00,$00,$00,$00
    db $00,$00

TNTBarrelDrawOrder1Offsets1:
    db $00,$00,$00,$00,$00,$05,$00,$00,$00,$00,$00,$0B,$00,$00,$00,$00
    db $00,$00

TNTBarrelDrawOrder2:
    SEP #$10
    LDX !SpriteIndex
    LDA.b #$02
    JSR TNTBarrelDrawSection1
RTS

TNTBarrelDrawSection0:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDTNTBarrel_Frame0
    %Draw(0, 1, "!KlobberBarrelHash0,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

TNTBarrelDrawSection1:
    PHA
    STZ !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    PLA
    REP #$21
    AND.w #$00FF
    ADC.w #!PoseIDTNTBarrel_Frame17
    %Draw(0, 1, "!KlobberBarrelHash1,x", "!LastFlip,x", "#$00", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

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
    dw $0000,$000C,$0018,$0023,$0027
NextPoses:
    db $01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$0B,$01,$02,$03,$04
    db $05,$06,$07,$08,$09,$0A,$0B,$0B,$01,$02,$03,$04,$05,$06,$07,$08
    db $09,$0A,$00,$01,$02,$03,$03,$00
Poses:
    db $00,$01,$02,$03,$04,$05,$06,$07,$08,$09,$0A,$0B,$0B,$0A,$09,$08
    db $07,$06,$05,$04,$03,$02,$01,$00,$0C,$0D,$0E,$0F,$10,$11,$12,$13
    db $14,$15,$16,$17,$18,$18,$17,$19
Times:
    db $04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04
    db $04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04,$04
    db $04,$04,$04,$04,$04,$04,$04,$04
Flips:
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
    db $00,$00,$00,$00,$00,$01,$01,$00
