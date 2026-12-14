# Guardian con tres secciones

Guardian es un sprite Normal con tres poses. La base reutiliza dos tiles estáticos de 16×16. El cuerpo alterna dos gráficos del ripper. La lámpara alterna dos tiles estáticos de 8×8 y queda oculta en la pose 2.

## Qué se toma de los sprites de referencia

- **MMXMetallC15** separa Main y Misc. `DynamicMain` elige el ID dinámico desde una tabla, `DynamicMisc` mantiene su propia entrada de caché y cada sección tiene una rutina de dibujo. Si una solicitud secundaria falla, restaura el estado que necesita para volver a dibujar la pose anterior. [Carga](<D:/Users/pndia/Documents/hacking/C3 2024/Sprites/Normal Sprites/MMXMetallC15 V1.1/MMXMetallC15.asm:474>) · [Dibujo](<D:/Users/pndia/Documents/hacking/C3 2024/Sprites/Normal Sprites/MMXMetallC15 V1.1/MMXMetallC15.asm:598>)
- **SMWMechaKoopa** usa el cuerpo como sección principal. Cada pie, los ojos, el fuego, la cabeza, la llave y la boca mantienen su propio hash. La lógica comprueba qué índices cambiaron y, cuando puede seguir dibujando la pose disponible, actualiza los timers de las entradas de caché. Las rutinas de dibujo reciben el hash de su sección. [Carga y restauración](<D:/Users/pndia/Documents/hacking/Requests/Yoshimaster/Pixi/sprites/SMWMechaKoopa.asm:1462>) · [Dibujo](<D:/Users/pndia/Documents/hacking/Requests/Yoshimaster/Pixi/sprites/SMWMechaKoopa.asm:1964>)

Antes, el ejemplo de Guardian proponía pedir los IDs y apilar los tres hashes en cada dibujo. La versión revisada deja **un hash persistente por sección** y separa **carga**, **mantenimiento de caché** y **dibujo**. La pila queda reservada para restaurar estado al actualizar varias secciones que cambian juntas.

## Archivos y poses

Para este ejemplo se exportan `GuardianBody`, `GuardianBase` y `GuardianLamp`, cada uno con su `.dynamicinfo`, `.drawinfo` y `.bin` bajo `DynamicXtreme/`. El ASM contiene las seis directivas de inclusión, una por cada DrawInfo y DynamicInfo. Los IDs de gráficos son independientes de los IDs de dibujo.

| Pose lógica | Body: gráficos / dibujo | Base: gráficos / dibujo | Lamp: gráficos / dibujo |
| --- | --- | --- | --- |
| 0 | `000 / Frame0` | `000 / Frame0` | `001 / Frame2` |
| 1 | `001 / Frame1` | `000 / Frame0` | `000 / Frame0` |
| 2 | `000 / Frame2` | `000 / Frame0` | Ausente |

Los DynamicInfo tienen `.Pose0..1 1` para Body, `.Pose0 2` para Base y `.Pose0..1 0q` para Lamp. Cada uno empieza con `PosesGraphics:` y el nombre de su BIN. Body tiene dos variantes gráficas y tres entradas de dibujo. Sus poses lógicas 0 y 2 comparten los bytes del ripper y cambian la posición de dibujo. Lamp tiene dos variantes gráficas y puede usar un DrawInfo de índice distinto, porque gráficos y dibujo se numeran por separado.

## ASM que genera Dyxen

Las rutinas siguientes muestran el caso concreto. Los alias `!GuardianBaseCacheSlot` y `!GuardianLampCacheSlot` representan dos bytes por instancia que el exportador debe asignar a tablas libres de la familia. La sección principal usa el estado estándar de Dynamic Xtreme. Los bytes auxiliares se inicializan en `$FF` y se invalidan junto con el hash principal cuando el sprite deja de mantener sus gráficos.

```asm
!BaseLastPoseHashIndex = !GuardianBaseCacheSlot
!LampLastPoseHashIndex = !GuardianLampCacheSlot

!BodyGraphicsBase = !DynamicPoseIDGuardianBody000
!LampGraphicsBase = !DynamicPoseIDGuardianLamp000
!BodyDrawBase = !PoseIDGuardianBody_Frame0
!LampDrawBase = !PoseIDGuardianLamp_Frame0

DynamicManagement:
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
    JSR UpdateSectionTimers
    SEC
RTS

.Prepare
    LDA !LastPoseIndex,x
    PHA
    LDA !LastPoseHashIndex,x
    PHA

    JSR DynamicBody
    BCC .RestoreBody

    LDA !BaseLastPoseHashIndex,x
    PHA
    JSR DynamicBase
    BCC .RestoreBase

    LDA !LampLastPoseHashIndex,x
    PHA
    JSR DynamicLamp
    BCC .RestoreLamp

    REP #$21
    TSC
    ADC.w #$0004
    TCS
    SEP #$20

    LDA !GlobalFlip,x
    EOR !LocalFlip,x
    STA !LastFlip,x
    BRA .UseLast

.RestoreLamp
    PLA
    STA !LampLastPoseHashIndex,x
.RestoreBase
    PLA
    STA !BaseLastPoseHashIndex,x
.RestoreBody
    PLA
    STA !LastPoseHashIndex,x
    PLA
    STA !LastPoseIndex,x
    BRA .UseLast

DynamicBody:
    LDA !PoseIndex,x
    TAY
    LDA BodyGraphicOffsets,y

    REP #$21
    AND.w #$00FF
    ADC.w #!BodyGraphicsBase
    %Upload(1, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "!PoseIndex,x", "!LastPoseIndex,x", "!LastPoseHashIndex,x", $00, $00, $00)
RTS

DynamicBase:
    REP #$20
    LDA.w #!DynamicPoseIDGuardianBase000
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!BaseLastPoseHashIndex,x", $00, $00, $00)
RTS

DynamicLamp:
    LDA !PoseIndex,x
    TAY
    LDA LampGraphicOffsets,y
    CMP #$FF
    BNE +
    STA !LampLastPoseHashIndex,x
    SEC
RTS
+
    REP #$21
    AND.w #$00FF
    ADC.w #!LampGraphicsBase
    %Upload(2, 0, 0, 0, 1, "!SafeFrameLowByte,x", "!SafeFrameHighByte,x", "", "", "!LampLastPoseHashIndex,x", $00, $00, $00)
RTS

Draw:
    JSR DrawBase
    JSR DrawBody
    JSR DrawLamp
RTS

DrawBase:
    LDA #$20
    STA !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    REP #$20
    LDA.w #!PoseIDGuardianBase_Frame0
    %Draw(0, 1, "!BaseLastPoseHashIndex,x", "!LastFlip,x", "!Palette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

DrawBody:
    LDA #$20
    STA !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    REP #$21
    LDA !LastPoseIndex,x
    AND.w #$00FF
    ADC.w #!BodyDrawBase
    !DXDraw
RTS

DrawLamp:
    LDA #$20
    STA !PropParam

    LDA #$02
    STA !MaxTilePriorityParam

    LDA !LastPoseIndex,x
    TAY
    LDA LampDrawOffsets,y
    CMP #$FF
    BNE +
RTS
+
    REP #$21
    AND.w #$00FF
    ADC.w #!LampDrawBase
    %Draw(0, 1, "!LampLastPoseHashIndex,x", "!LastFlip,x", "!Palette,x", "!SpriteXLow,x", "!SpriteXHigh,x", "!SpriteYLow,x", "!SpriteYHigh,x")
RTS

BodyGraphicOffsets:
    db $00,$01,$00

LampGraphicOffsets:
    db $01,$00,$FF

LampDrawOffsets:
    db $02,$00,$FF
```

`UpdateSectionTimers` genera un bloque por hash, con el mismo patrón que los sprites de referencia. Por ejemplo, el de la base:

```asm
    LDA !BaseLastPoseHashIndex,x
    CMP #$FF
    BEQ +

    ASL A
    TAX

    LDA DX_Timer
    STA DX_Dynamic_Pose_TimeLastUse,x
    LDA DX_Timer+1
    STA DX_Dynamic_Pose_TimeLastUse+1,x

    LDX !SpriteIndex
+
```

El orden de SpriteCode queda **paleta → DynamicManagement → Draw → interacción y animación**. Las salidas tempranas alcanzan `.UseLast` con ramas cortas. Al preparar la pose nueva, cada sección respalda su estado al llegar a ella. Las etiquetas de restauración deshacen los respaldos en orden inverso. La ruta exitosa libera los cuatro bytes con `TSC` y `TCS`. El flip se calcula tras el éxito de todas las cargas.

Body usa `PoseIndex` para leer un offset de 8 bits y lo suma a `!BodyGraphicsBase` en 16 bits. De esta forma, las poses lógicas 0 y 2 comparten la variante gráfica 0. Para mover todos los gráficos de Body a otro rango consecutivo basta cambiar `!BodyGraphicsBase`. El dibujo de Body usa directamente `!BodyDrawBase + LastPoseIndex` porque su mapa es la identidad.

La carga pasa el ID resuelto a `%Upload` con `checkLast = 0` para que Carry indique el resultado de esa solicitud. Si el mapa gráfico es la identidad y la rutina admite el fallback estándar, puede usar `!Upload` con el ID base. En una transacción entre secciones, el wrapper normal también devuelve Carry activo al conservar la pose anterior. [Contrato de Upload](<D:/Users/pndia/Documents/GitHub/Dynamic-X/docs/DYNAMIC_XTREME_ASM_API.md:331>)

Lamp consulta dos mapas relativos independientes. Al encontrar `$FF` en el mapa gráfico marca la sección ausente, y al encontrarlo en el mapa de dibujo retorna antes de sumar la base. Los IDs de gráficos y dibujo conservan su rango consecutivo aunque Dynamic Xtreme comparta datos o rutinas. Para usar offsets, Dyxen debe emitir las variantes en el mismo orden que usa el mapa. Si se reserva `$FF` como ausencia, el offset máximo es `$FE`. Con 256 variantes y poses ausentes se separa el indicador de presencia. [Asignación de IDs](<D:/Users/pndia/Documents/GitHub/Dynamic-X/docs/DYNAMIC_XTREME_ARCHITECTURE.md:329>) Base tiene una sola entrada gráfica y de dibujo, así que sus tablas se reducen a constantes. `UpdateSectionTimers` renueva el conjunto definitivo y omite las secciones ausentes. Hitman recibe el contexto de la pose lógica confirmada, sumado en 16 bits, y su flip correspondiente.

[Guardia PIXI de Dynamic Xtreme](<D:/Users/pndia/Documents/GitHub/Dynamic-X/DynamicXtremeLibrary/Routines/DX/AllowedGamemode.asm:1>) · [Macros de carga](<D:/Users/pndia/Documents/GitHub/Dynamic-X/DynamicXtremeLibrary/ExtraDefines/Macros/DynamicSpritesMacros.asm:198>) · [Fallback de Upload](<D:/Users/pndia/Documents/GitHub/Dynamic-X/docs/DYNAMIC_XTREME_ASM_API.md:331>)

Queda por asignar los bytes auxiliares por familia y ensamblar la plantilla con Dynamic Xtreme antes de implementarla.

Los `BRA .UseLast` ilustran el caso corto. El exportador decide cada salto según el desplazamiento real. Si las secciones adicionales lo dejan fuera de rango, genera `JMP .UseLast`.
