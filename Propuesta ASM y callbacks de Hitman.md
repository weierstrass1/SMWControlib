# Propuesta de ASM y callbacks de Hitman para Dyxen

## Inicialización del sprite

Antes, el INIT normal aplicaba `AND #$04` directamente al ExtraBit y leía `!Version,x` aunque no hubiera paleta dinámica. La rutina de animación tenía un wrapper, pero el INIT no lo llamaba.

```asm
    LDA !ExtraBits,x
    AND #$04
    STA !GlobalFlip,x
    ; El INIT termina sin inicializar la animación.
    RTL
```

Después, el INIT normal obtiene el volteo como 0 o 1. Cuando hay animaciones, llama al wrapper con el índice de la animación inicial para aplicar su primera pose, su tiempo y su volteo antes del primer dibujo.

```asm
    LDA !ExtraBits,x : LSR #2 : AND #$01
    STA !GlobalFlip,x

    LDA.b #!RenderBoxXDistanceOutOfScreenEyeRock
    STA !RenderXDistanceOutOfScreen,x
    LDA.b #!RenderBoxYDistanceOutOfScreenEyeRock
    STA !RenderYDistanceOutOfScreen,x

    LDA #$00
    JSR InitWrapperChangeAnimationFromStart
    RTL
```

La plantilla actual ya contiene las escrituras de RenderDistance. Se conservan y se comprueba que sus defines usen el nombre normalizado del `.drawinfo`. Si el proyecto carece de animaciones, el INIT deja `!PoseIndex,x` en 0 y omite el wrapper. Cluster y Extended usan sus propias tablas de Dynamic Xtreme. Su rutina `Start` inicializa el estado con `RTS` y recibe el volteo del código que crea el sprite. El valor para `!HitmanSprite1Flip` se prepara según el contrato de cada plantilla y el volteo efectivo de la pose.

## Animación

Antes, la rutina leía `Poses,y` pero la tabla se llamaba `Frames`. También escribía en `!AnimationFrameIndex,x`.

```asm
    LDA Poses,y
    STA !PoseIndex,x
    LDA !Scratch2
    STA !AnimationFrameIndex,x

Frames:
    db >af.
```

Después, `!AnimationPoseIndex,x` es el paso dentro de la animación y `!PoseIndex,x` es la pose del sprite. Se eliminan `FrameIndex` y `AnimationFrameIndex` del ASM generado. Tanto el wrapper como el avance de animación llaman a la misma rutina para aplicar un paso.

```asm
; Y apunta al paso en las tablas de animación.
ApplyAnimationPose:
    LDA Poses,y
    STA !PoseIndex,x
    LDA Times,y
    STA !AnimationTimer,x
    ; Cargar Flips,y cuando la animación usa volteo local.
    RTS

Poses:
    db >af.
```

Mientras el contador siga activo, basta con decrementarlo. Al vencer, se calcula el siguiente paso y se aplica la transición configurada al llegar al final. Por ejemplo, si la animación tiene las poses 2, 4 y 8 y vuelve al segundo paso, la secuencia es 2 → 4 → 8 → 4. El primer dibujo usa la pose 2.

## Paleta dinámica

Si se eligió la paleta binaria junto con los recursos dinámicos, se genera `PaletteManagement`. En Normal, el INIT toma la versión del nibble bajo de `!ExtraByte1,x`. Cluster y Extended reciben la configuración al crearse.

```asm
; INIT de un sprite Normal con paleta dinámica
    LDA !ExtraByte1,x : AND #$0F : STA !Version,x

; Se llama en cada pasada de la rutina larga, antes del dibujo.
PaletteManagement:
    REP #$20
    LDA.w #!EyeRockPaletteTableOffset
    !PaletteAssignment
    RTS
```

El símbolo del ejemplo representa el offset de la tabla de paletas que genera Dynamic Xtreme. Si solo se exportó un banco, se selecciona la entrada 0 para la carga y se conserva la versión lógica del sprite. El flujo principal comprueba Carry y reintenta en la siguiente pasada si todavía no hay una paleta utilizable. Si se exporta únicamente el `.bin`, se guarda como recurso independiente.

## Menú de hitboxes y callbacks

En el menú de hitboxes, añadir **Usar callbacks**, desmarcado por defecto para proyectos nuevos y anteriores. Al activarlo, la hitbox seleccionada muestra dos combos editables.

| Campo en HitboxInfo | Valor inicial para Normal |
|---|---|
| `.OnPlayerCollision` | `CheckBounce` |
| `.OnPlayerNonCollision` | `CheckPlayerIsAbove` |

Cada combo permite elegir una rutina de Hitman, elegir `Nothing` para ese evento o crear una rutina nueva. Las opciones incorporadas se filtran por la familia compatible. Por ejemplo, Hitman documenta `CheckBounceCluster` para Cluster. Si el tipo elegido no tiene un equivalente confirmado, el evento queda en `Nothing` hasta que se elija una rutina compatible. Los callbacks de rebote incorporados conservan el flujo de preparación y consumo de resultados de Hitman.

Guardar el interruptor y las selecciones por caja en el `.dyx`, preservarlas al duplicar una caja e incluirlas al comparar cajas para exportación. Así, dos rectángulos idénticos con callbacks distintos generan dos definiciones. Validar nombres de rutina como etiquetas ASM y reutilizar el mismo archivo si se selecciona un callback nuevo en varias cajas.

### Exportación

Antes, HitboxInfo solo incluía la geometría y el ASM siempre llamaba a la entrada con callbacks.

```asm
    JSL !Hitman_Base_PlayerNormalSpriteInteraction
```

Con **Usar callbacks** apagado, el ASM llama a `!Hitman_Base_PlayerNormalSpriteInteractionWithoutCallback`, o su equivalente para Cluster o Extended. En esta entrada, Carry indica contacto con Mario. Con el interruptor encendido, se usa la entrada con callbacks de la familia y se agregan los campos por caja.

```text
Hitbox0:
    .XOffset $FFF8
    .YOffset $FFF8
    .Width $0010
    .Height $0010
    .OnPlayerCollision RegistrarContacto
    .OnPlayerNonCollision CheckPlayerIsAbove
```

Para `RegistrarContacto`, Dyxen genera `Callbacks/RegistrarContacto.asm` al lado de los recursos exportados.

```asm
RegistrarContacto:
    RTL
```

El exportador conserva el contenido si el archivo del callback ya existe. Hitman busca estas rutinas en su carpeta `Routines/`. Para instalarlas, se copian allí los archivos de `Callbacks/` y se ejecuta Hitman Tool. Las rutinas incorporadas ya están en esa instalación.

## Comprobaciones

- Exportar un sprite sin animación y otro cuya pose inicial sea distinta de 0. Verificar INIT, temporización y vuelta al paso de bucle.
- Exportar con y sin paleta dinámica. Verificar la lectura de versión, la asignación del banco y el reintento cuando falle la carga.
- Exportar hitboxes con los callbacks apagados, con los predeterminados y con uno nuevo usado por dos cajas. Reabrir el `.dyx`, verificar que conserva la selección y comprobar que una reexportación preserva el callback editado.
- Ensamblar una plantilla de cada familia y probar en ROM el primer dibujo, RenderDistance y el resultado de ambas entradas de Hitman. Standalone sigue deshabilitado.
