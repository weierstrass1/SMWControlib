# Propuesta de ASM compacto para Dyxen

El patrón es el de Flagdx para carga y dibujo, y DKCFuelPlatform para interacción. Las cantidades aproximadas cuentan instrucciones y macros del cuerpo, aparte de la etiqueta y el retorno. Se mantiene una instrucción por línea.

## Carga de pose y paleta

En `BuildExportAsm` de `TestWindows/testwindows.cs`, estos son los bloques actuales para un sprite de ejemplo.

```asm
PoseManagement:
    LDA !LastPoseHashIndex,x
    CMP #$FF
    BNE +
    LDA !PoseIndex,x
    EOR #$FF
    STA !LastPoseIndex,x
+
    REP #$20
    LDA.w #!DynamicPoseIDEyeRock000
    !Upload
    RTS

PaletteManagement:
    LDA !Version,x
    PHA
    LDA #$00
    STA !Version,x
    REP #$20
    LDA.w #!EyeRockPaletteTableOffset
    !PaletteAssignment
    PLA
    STA !Version,x
    RTS
```

Los reemplazaría por las mismas entradas que usa Flagdx. Las dos reciben A e índices de 8 bits y devuelven en Carry si el recurso está disponible, según la macro instalada.

```asm
PoseManagement:
    REP #$20
    LDA.w #!DynamicPoseIDEyeRock000
    !Upload
RTS

PaletteManagement:
    REP #$20
    LDA.w #!EyeRockPaletteTableOffset
    !PaletteAssignment
RTS
```

- **Pose.** Con hasta 255 poses, `$FF` queda libre para inicializar `!LastPoseIndex`. Para exactamente 256 poses, mantener la comprobación de caché en la ruta que llama a `PoseManagement`. Así funciona la pose 255 incluso si el primer upload ocurre después de avanzar la animación fuera de pantalla.
- **Paleta.** Mantener la lectura de `!Version` en INIT. Si se exporta una sola paleta, usar su mismo nombre en las 16 entradas de `Palettes:`. El lector local conserva las entradas de la tabla y el gestor carga el archivo una sola vez. Por ejemplo, las versiones 0 y 15 de EyeRock apuntan al mismo banco exportado. Validar la tabla generada con Dynamic Xtreme antes de retirar el guardado temporal de la versión.

## Draw

Hoy el bloque dinámico apila el slot, usa X para indexar la tabla, restaura el slot y comprueba la pose vacía en todos los proyectos.

```asm
DrawPose:
    LDA #$20
    STA !PropParam
    LDA #$02
    STA !MaxTilePriorityParam
    PHX
    REP #$30
    LDA !LastPoseIndex,x
    AND #$00FF
    ASL
    TAX
    LDA DrawPoseIds,x
    SEP #$10
    PLX
    CMP #$FFFF
    BNE +
    SEP #$20
    RTS
+
    !DXDraw
    RTS
```

Para un DrawInfo cuyos IDs quedan en el orden de la pose, usar el bloque de Flagdx.

```asm
Draw:
    LDA #$20
    STA !PropParam
    LDA #$02
    STA !MaxTilePriorityParam

    REP #$21
    LDA !LastPoseIndex,x
    AND.w #$00FF
    ADC.w #!PoseIDEyeRock_Frame0
    !DXDraw
RTS
```

Cuando se exporta un grupo como `Frame_Pose[0,2]`, mantener la tabla de IDs. En ese caso, el tramo desde `REP` hasta `ADC` se reemplaza por lo siguiente. Y indexa la tabla y X conserva el slot. La salida deja A en 16 bits e índices en 8 para `!DXDraw`.

```asm
    REP #$30
    LDA !LastPoseIndex,x
    AND.w #$00FF
    ASL A
    TAY
    LDA DrawPoseIds,y
    SEP #$10
```

Emitir la comprobación de pose vacía solo cuando exista una. En estático se usa `!PoseIndex` y la macro estática de dibujo, con el volteo efectivo preparado antes. Generar cada variante directamente para que cada sprite tenga solo el código que usa.

## Interacción con Mario

Este es el bloque actual de la variante normal sin callbacks.

```asm
InteractMarioSprite:
    LDA !LastFlip,x
    AND #$03
    STA.b !HitmanSprite1Flip
    LDA !LastPoseIndex,x
    REP #$21
    AND.w #$00FF
    ADC.w #!EyeRockHitboxContext
    JSL !Hitman_Base_PlayerNormalSpriteInteractionWithoutCallback
    RTS
```

Después, la llamada recibe directamente el volteo efectivo de Dynamic Xtreme y la pose. Con una sola pose se puede cargar el contexto como inmediato, igual que DKCFuelPlatform. Esa variante tiene seis instrucciones con el retorno incluido.

```asm
InteractMarioSprite:
    LDA !LastFlip,x
    STA.b !HitmanSprite1Flip

    REP #$21
    LDA.w #!EyeRockHitboxContext
    JSL !Hitman_Base_PlayerNormalSpriteInteractionWithoutCallback
RTS
```

Con varias poses, en el bloque anterior se sustituye `LDA.w #!EyeRockHitboxContext` por `LDA !LastPoseIndex,x`, `AND.w #$00FF` y `ADC.w #!EyeRockHitboxContext`. Para un sprite estático se usa `!PoseIndex`. Con callbacks se selecciona la entrada correspondiente de Hitman. Cuando el sprite usa rebote, el flujo visible llama a la preparación, la interacción y la respuesta como pasos separados, reutilizando las rutinas instaladas cuyo contrato coincida. El callback personalizado conserva su `RTL` y decide su respuesta.

## Animación

Antes, cada paso que avanza carga el índice de animación en 16 bits, consulta longitud y transición, vuelve a sumar el offset y usa la pila para conservar el paso.

```asm
.advance
    JSR ReadAnimationOffset
    LDA !AnimationPoseIndex,x
    AND #$00FF
    INC A
    CMP AnimationLengths,y
    BCC ApplyAnimationPose
    LDA AnimationTransitions,y

ApplyAnimationPose:
    PHA
    CLC
    ADC AnimationOffsets,y
    TAY
    PLA
    SEP #$20
    STA !AnimationPoseIndex,x
    LDA Poses,y
    STA !PoseIndex,x
    LDA Times,y
    STA !AnimationTimer,x
>LocalFlip
    SEP #$10
    RTS

ReadAnimationOffset:
    REP #$30
    LDA !AnimationIndex,x
    AND #$00FF
    ASL
    TAY
    RTS
```

Para un total de hasta 256 pasos, `!AnimationPoseIndex` contiene el índice absoluto en las tablas de animación. El generador calcula `NextPoses` al exportar. Las transiciones quedan en los datos y toda la rutina opera con A, X e Y de 8 bits.

```asm
AnimationRoutine:
    LDA !AnimationTimer,x
    BEQ .Advance
    CMP #$FF
    BEQ +
    DEC !AnimationTimer,x
+
RTS

.Advance
    LDY !AnimationPoseIndex,x
    LDA NextPoses,y
    TAY

ApplyAnimationPose:
    TYA
    STA !AnimationPoseIndex,x
    LDA Poses,y
    STA !PoseIndex,x
    LDA Times,y
    STA !AnimationTimer,x
RTS
```

El wrapper de INIT da a `ApplyAnimationPose` el primer índice de la animación. Cuando hay volteos por paso, el bloque también copia `Flips,y` a `!LocalFlip,x`. Por ejemplo, una animación circular con poses 2, 4 y 8 tiene `Poses: db $02,$04,$08` y `NextPoses: db $01,$02,$00`. En una animación de una sola pasada, el último índice apunta a sí mismo. Los proyectos con más de 256 pasos siguen con el recorrido de 16 bits para conservar su capacidad.

## Verificación

Comparar el ASM exportado con Flagdx y DKCFuelPlatform. Comprobar primer dibujo, pose 255, agrupaciones, poses vacías, versiones 0 y 15, animación de una sola pasada y bucles. Ensamblar con las dependencias instaladas y comprobar por separado en ROM los retornos de Carry y el comportamiento de callbacks y animación.
