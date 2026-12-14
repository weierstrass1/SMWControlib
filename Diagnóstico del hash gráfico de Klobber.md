# Diagnóstico del hash gráfico de Klobber

Encontré una ruta concreta donde Klobber puede dibujar desde un espacio de VRAM asignado a otra pose. Ocurre si sale del área de render y vuelve con la misma pose lógica.

## Qué pasa

1. Al salir, `.ShortRoutine` pone los hashes de los pies y el barril en `$FF`. Conserva el hash de la cabeza en `!LastPoseHashIndex,x` y conserva `!LastPoseIndex,x`. Esa ruta deja de renovar la última utilización de la cabeza. [Ruta fuera de pantalla](D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/sprites/DKC2Klobber/DKC2Klobber.asm:97)
2. Dynamic Xtreme puede retirar la pose de la cabeza y reutilizar el slot del hash. Su índice es una posición reutilizable de la tabla. La expulsión invalida el ID registrado en el slot y una solicitud posterior puede escribir allí otro offset. [Expulsión del hash](D:/Users/pndia/Documents/GitHub/SpritesWIP/DynamicXtreme/Patch/Features/Implementation/HashMap.asm:126) · [Asignación de espacio](D:/Users/pndia/Documents/GitHub/SpritesWIP/DynamicXtreme/Patch/Features/Implementation/DynamicSpriteSystem.asm:106)
3. Si vuelve con `PoseIndex == LastPoseIndex`, Klobber salta a `.UseLast`. Esa ruta acepta la pose sin comprobar sus hashes. `TouchHash` incluso puede renovar el slot reutilizado. El dibujo de cabeza le pasa ese índice a `SetPropertyAndOffset`, que toma el offset actual del slot. El ID de dibujo puede ser el de la cabeza y el offset corresponder a gráficos ajenos. Los pies y el barril, con hash `$FF`, se omiten hasta que haya una carga nueva. [Decisión de reutilizar](D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/sprites/DKC2Klobber/DKC2Klobber.asm:192) · [Resolución del offset](D:/Users/pndia/Documents/GitHub/SpritesWIP/DynamicXtreme/Patch/Features/Routines/DynamicPosesRoutines.asm:235)

## Cómo comprobarlo en el emulador

Al regresar a pantalla, registrar `PoseIndex`, `LastPoseIndex` y `LastPoseHashIndex`. Si los índices de pose coinciden, comprobar que `DX_Dynamic_Pose_ID[2 × hash]` contiene `DynamicPoseIDHead000 + LastPoseIndex`. Un ID distinto confirma que se reutilizó ese slot. Si el fallo aparece desde la primera carga, comparar primero el ID solicitado en `LoadBarrel` y el ID de dibujo calculado en `DrawBarrel`, junto con la versión y la pose maestra. [Carga y dibujo del barril](D:/Users/pndia/Documents/GitHub/SpritesWIP/Pixi/sprites/DKC2Klobber/DKC2Klobber.asm:487)

La corrección local consiste en invalidar también `LastPoseIndex` y `LastPoseHashIndex` al salir del área de render. Al volver se solicita de nuevo el conjunto completo. Si una solicitud falla, `.UseLast` ve `LastPoseIndex = $FF` y evita dibujar una pose inválida.

El defecto está comprobado por lectura del ASM. Falta confirmar con una traza si es el mismo que viste en juego.
