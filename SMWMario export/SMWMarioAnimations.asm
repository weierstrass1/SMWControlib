AnimationStarts:
    dw NextPoses_Idle_0-NextPoses
    dw NextPoses_LookUp_1-NextPoses
    dw NextPoses_Duck_2-NextPoses
    dw NextPoses_Walk_3-NextPoses
    dw NextPoses_Run_4-NextPoses
    dw NextPoses_Diagonal_5-NextPoses
    dw NextPoses_WallWalk_6-NextPoses
    dw NextPoses_Brake_7-NextPoses
    dw NextPoses_Jump_8-NextPoses
    dw NextPoses_Fall_9-NextPoses
    dw NextPoses_RunJump_10-NextPoses
    dw NextPoses_SpinJump_11-NextPoses
    dw NextPoses_Sit_12-NextPoses
    dw NextPoses_Kick_13-NextPoses
    dw NextPoses_Victory_14-NextPoses
    dw NextPoses_CarryIdle_15-NextPoses
    dw NextPoses_CarryLookUp_16-NextPoses
    dw NextPoses_CarryDuck_17-NextPoses
    dw NextPoses_CarryWalk_18-NextPoses
    dw NextPoses_Ride_19-NextPoses
    dw NextPoses_RideHit_20-NextPoses
    dw NextPoses_RideFlip_21-NextPoses
    dw NextPoses_RideDuck_22-NextPoses
    dw NextPoses_RideVictory_23-NextPoses
    dw NextPoses_ClimbBack_24-NextPoses
    dw NextPoses_ClimbFront_25-NextPoses
    dw NextPoses_ClimbBackHit_26-NextPoses
    dw NextPoses_ClimbFrontHit_27-NextPoses
    dw NextPoses_ClimbBackToFront_28-NextPoses
    dw NextPoses_ClimbFrontToBack_29-NextPoses
    dw NextPoses_Balloon_30-NextPoses
    dw NextPoses_Fireball_31-NextPoses
    dw NextPoses_Bomb_32-NextPoses
    dw NextPoses_Fly1_33-NextPoses
    dw NextPoses_Fly2_34-NextPoses
    dw NextPoses_Fly3_35-NextPoses

NextPoses:
.Idle_0
    db $00
.LookUp_1
    db $00
.Duck_2
    db $00
.Walk_3
    db $01,$02,$00
.Run_4
    db $01,$02,$00
.Diagonal_5
    db $00
.WallWalk_6
    db $01,$02,$00
.Brake_7
    db $00
.Jump_8
    db $00
.Fall_9
    db $00
.RunJump_10
    db $00
.SpinJump_11
    db $01,$02,$03,$00
.Sit_12
    db $00
.Kick_13
    db $00
.Victory_14
    db $00
.CarryIdle_15
    db $00
.CarryLookUp_16
    db $00
.CarryDuck_17
    db $00
.CarryWalk_18
    db $01,$02,$00
.Ride_19
    db $00
.RideHit_20
    db $01,$02,$03,$04,$04
.RideFlip_21
    db $01,$01
.RideDuck_22
    db $00
.RideVictory_23
    db $00
.ClimbBack_24
    db $01,$00
.ClimbFront_25
    db $01,$00
.ClimbBackHit_26
    db $00
.ClimbFrontHit_27
    db $00
.ClimbBackToFront_28
    db $01,$02,$03,$04,$04
.ClimbFrontToBack_29
    db $01,$02,$03,$04,$04
.Balloon_30
    db $00
.Fireball_31
    db $00
.Bomb_32
    db $00
.Fly1_33
    db $00
.Fly2_34
    db $00
.Fly3_35
    db $01,$02,$03,$03

Poses:
.Idle_0
    db $00
.LookUp_1
    db $01
.Duck_2
    db $02
.Walk_3
    db $03,$04,$05
.Run_4
    db $06,$07,$08
.Diagonal_5
    db $09
.WallWalk_6
    db $0A,$0B,$0C
.Brake_7
    db $0D
.Jump_8
    db $0E
.Fall_9
    db $0F
.RunJump_10
    db $10
.SpinJump_11
    db $11,$12,$13,$14
.Sit_12
    db $15
.Kick_13
    db $16
.Victory_14
    db $17
.CarryIdle_15
    db $19
.CarryLookUp_16
    db $1A
.CarryDuck_17
    db $1B
.CarryWalk_18
    db $1C,$1D,$1E
.Ride_19
    db $1F
.RideHit_20
    db $20,$21,$25,$21,$20
.RideFlip_21
    db $22,$22
.RideDuck_22
    db $23
.RideVictory_23
    db $24
.ClimbBack_24
    db $26,$27
.ClimbFront_25
    db $28,$29
.ClimbBackHit_26
    db $2A
.ClimbFrontHit_27
    db $2B
.ClimbBackToFront_28
    db $2C,$2D,$2E,$2F,$30
.ClimbFrontToBack_29
    db $30,$2F,$2E,$2D,$2C
.Balloon_30
    db $31
.Fireball_31
    db $32
.Bomb_32
    db $33
.Fly1_33
    db $34
.Fly2_34
    db $35
.Fly3_35
    db $36,$37,$38,$39

Times:
.Idle_0
    db $04
.LookUp_1
    db $04
.Duck_2
    db $04
.Walk_3
    db $04,$04,$04
.Run_4
    db $04,$04,$04
.Diagonal_5
    db $04
.WallWalk_6
    db $04,$04,$04
.Brake_7
    db $04
.Jump_8
    db $04
.Fall_9
    db $04
.RunJump_10
    db $04
.SpinJump_11
    db $04,$04,$04,$04
.Sit_12
    db $04
.Kick_13
    db $04
.Victory_14
    db $04
.CarryIdle_15
    db $04
.CarryLookUp_16
    db $04
.CarryDuck_17
    db $04
.CarryWalk_18
    db $04,$04,$04
.Ride_19
    db $04
.RideHit_20
    db $04,$04,$04,$04,$04
.RideFlip_21
    db $04,$04
.RideDuck_22
    db $04
.RideVictory_23
    db $04
.ClimbBack_24
    db $04,$04
.ClimbFront_25
    db $04,$04
.ClimbBackHit_26
    db $04
.ClimbFrontHit_27
    db $04
.ClimbBackToFront_28
    db $04,$04,$04,$04,$04
.ClimbFrontToBack_29
    db $04,$04,$04,$04,$04
.Balloon_30
    db $04
.Fireball_31
    db $04
.Bomb_32
    db $04
.Fly1_33
    db $04
.Fly2_34
    db $04
.Fly3_35
    db $04,$04,$04,$04

Flips:
.Idle_0
    db $00
.LookUp_1
    db $00
.Duck_2
    db $00
.Walk_3
    db $00,$00,$00
.Run_4
    db $00,$00,$00
.Diagonal_5
    db $00
.WallWalk_6
    db $00,$00,$00
.Brake_7
    db $00
.Jump_8
    db $00
.Fall_9
    db $00
.RunJump_10
    db $00
.SpinJump_11
    db $00,$00,$00,$00
.Sit_12
    db $00
.Kick_13
    db $00
.Victory_14
    db $00
.CarryIdle_15
    db $00
.CarryLookUp_16
    db $00
.CarryDuck_17
    db $00
.CarryWalk_18
    db $00,$00,$00
.Ride_19
    db $00
.RideHit_20
    db $00,$00,$00,$00,$00
.RideFlip_21
    db $00,$01
.RideDuck_22
    db $00
.RideVictory_23
    db $00
.ClimbBack_24
    db $00,$00
.ClimbFront_25
    db $00,$00
.ClimbBackHit_26
    db $00
.ClimbFrontHit_27
    db $00
.ClimbBackToFront_28
    db $00,$00,$00,$00,$00
.ClimbFrontToBack_29
    db $00,$00,$00,$00,$00
.Balloon_30
    db $00
.Fireball_31
    db $00
.Bomb_32
    db $00
.Fly1_33
    db $00
.Fly2_34
    db $00
.Fly3_35
    db $00,$00,$00,$00
