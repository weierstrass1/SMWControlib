# Memorias de Dyxen

Archivado el 3 de diciembre de 2026. Resume los temas trabajados en este chat. Cada propuesta, diagnóstico y archivo de prueba conserva su propio detalle.

## Proyecto y forma de trabajo

Dyxen edita sprites de Super Mario World, incluidos enemigos, plataformas, players y las familias Normal, Cluster y Extended. El código está en SMWControlib. El usuario prefiere respuestas breves en español y propuestas en Markdown con código anterior, nuevo y ejemplos. Una propuesta se implementa cuando el usuario lo pide. Para el ASM, partir de sprites propios como Flagdx, DKCFuelPlatform o SMB2Ostro. Mantener una instrucción por línea, aire entre bloques, retornos al margen izquierdo y el orden INIT, MAIN y SpriteCode. Las macros usan etiquetas locales de macro. Rutinas fijas reutilizables van en PIXI. Las pruebas de `tests/dyxen/` deben conservarse intactas salvo autorización explícita. Corregir las causas en producción.

Referencias locales consultadas: `../SpritesWIP/AGENTS.md`, `../SpritesWIP/Revisión ASM de SMWControlib.md`, `../SpritesWIP/Informe de legibilidad ASM de SMWControlib.md`, `../Dynamic-X/docs/SNES_65C816_ASM_REFERENCE.md`, `../Dynamic-X/docs/SNESLab`, `../HitmanToolSA1/SNESLab` y el desensamblado SMWDisC del usuario.

## Sprite Ripper y TileOptimizer

- Detener debe descartar la pose en cálculo, dejar ajustar parámetros y permitir reintentar. Cancelar definitivamente impide que se añadan poses después. Se trabajaron la cancelación y las excepciones de Stop/Cancel.
- EyeRock es una hoja horizontal de más de 190 poses. La pose 29, con bordes diagonales y muchas configuraciones mixtas, fue el cuello de botella. Con cero tiles de 8×8 se resolvía más rápido. Una cobertura de 21 tiles de 16×16 y uno de 8×8 fue la mejor candidata discutida para una configuración, sin prueba de óptimo global en esa ejecución.
- Se estudiaron restricciones por bordes y esquinas, elección de píxel con menos candidatos, poda por diferencias del sobrante y cotas para certificar optimalidad. Las pruebas acordadas para EyeRock usaban poses seleccionadas y límites de tiempo. El barril `DKCBarrelSimplifiedStyle.png` fue otro caso de lentitud, especialmente en el frame 2.
- En el ripper, Extra Children queda en 0. El límite por pose ofrece 5, 10, 20, 30 y 45 segundos, y 1, 5 y 10 minutos, con 1 minuto por defecto. Al vencer se usa la mejor cobertura completa encontrada. Una solución obtenida por límite de tiempo puede carecer de certificación de optimalidad.
- Priorizar bytes de VRAM transferidos sobre el número de objetos, con límite de tiles para contener la fragmentación. En EyeRock pose 0, un tile de 16×16 y dos de 8×8 transfieren 192 bytes frente a 256 de dos tiles de 16×16. La pose aislada está en `SM64EyeRock_pose_0.png`.

## Aplicación y proyectos

- Migración a .NET 10. Se retiraron Asar, Scintilla y el editor experimental del proyecto de Dyxen.
- Formato `.dyx` para proyectos estáticos y dinámicos. Los gráficos de cada pose dinámica se serializan como Base64 en XML. Se revisaron la sincronización de edición de poses dinámicas, sus gráficos al cambiar de pose y la pestaña de hitboxes.
- El archivo guarda el pivote firmado X/Y. Los proyectos vacíos empiezan en (8,8). Si faltan esos campos en un archivo anterior, se usa el pivote de la primera pose, con compatibilidad para el centro histórico de importación.
- El extractor abre primero el selector de carpetas Windows. Valida nombres alfanuméricos que empiecen por letra. Recuerda la carpeta y opciones de la última exportación exitosa durante la sesión. Permite elegir SP1–SP4, paleta general, código y paleta binaria dinámica.

## Exportación integrada y ASM

- `DynamicXtreme/` contiene DrawInfo y, si corresponde, DynamicInfo y los BIN. `HitmanTool/` contiene HitboxInfo y, para Normal, `Nombre.hitman.json` enlazado por `inchmprop`. DrawInfo agrupa poses iguales con listas o rangos. DynamicInfo agrupa tamaños consecutivos. El ASM usa suma directa si los IDs de dibujo son consecutivos y una tabla si la agrupación los reordena.
- El pivote del editor se exporta directamente en ambos formatos. Desde la corrección en Dynamic Xtreme, ambos lectores calculan el espejo con `2 × pivote − posición − dimensión`. Pivote 8, posición 0 y tamaño 16 conservan la posición. Se revisaron las fórmulas y Dyxen compiló.
- En INIT de Normal, leer ExtraBit con desplazamiento de dos y máscara 1. Inicializar distancias de render desde DrawInfo y llamar al wrapper de animación cuando exista. La paleta dinámica lee versión del nibble bajo de ExtraByte1 y usa PaletteAssignment. Cuando se exporta un solo banco, las 16 versiones apuntan al mismo archivo; se verificó su lectura y la deduplicación del BIN.
- La tabla de animación se llama `Poses`. `AnimationStarts` contiene words y el cálculo usa índices de 16 bits. El siguiente paso es relativo al inicio de la animación. `CalculateAnimationOffset` ubica ese inicio y la rutina sale temprano si $8A es distinto de 0. 
- Hitman recibe el volteo efectivo y el contexto más !LastPoseIndex. Sin callbacks utiliza WithoutCallback. Con callbacks, Carry indica el resultado de callbacks. El ASM genera un `DefaultAction` editable y deja la respuesta al autor del sprite.
- El menú de hitboxes permite activar callbacks y crear rutinas por caja. Para Normal, los valores iniciales son CheckBounce y CheckPlayerIsAbove. Los personalizados se exportan a `Callbacks/` con su nombre y RTL; una reexportación conserva los existentes. Hitman consume los callbacks instalados en su carpeta Routines. Las selecciones se guardan en `.dyx`.

## Standalone y OAM

- Standalone solo para estáticos. El sprite exporta su ASM y tablas en `Dyxen/NombrePoses.asm`. La librería compartida se instala desde `ASM/` según el README. `DyxenGraphics.asm` va a `PIXI/asm/ExtraDefines`; las rutinas están en `PIXI/routines/Dyxen`, con archivos sin prefijo y llamadas cuyo nombre genera PIXI a partir de la carpeta.
- Hay macros públicas para Normal, Cluster y Extended. Se especializan sobre todas las poses. Un tile por pose sale sin bucle. Los campos constantes se pasan como números, `"s"` selecciona una tabla y `"n"` deshabilita un eje. Los offsets se separan en XOffset, YOffset, XOffsetFlip e YOffsetFlip. El tile, el tamaño y las propiedades se comparten entre orientaciones.
- Normal carece de Started y usa SpriteMiscTable6 para AnimationIndex. Cluster y Extended usan misc 1–5 para Started, pose, animación, paso y timer. Si hay volteo, FlipState usa su propia tabla. Para Cluster y Extended es misc 6; debe estar disponible en el hack.
- Normal calcula origen completo y flags de pantalla, conserva el índice OAM asignado por PIXI y valida cada tile antes de escribir $0300/$0460. Esto corrige la pérdida de piezas visibles cuando GetDrawInfo sale por el origen. Cluster y Extended validan posiciones completas y escriben en $0200/$0420. El índice para tamaño y X alta se calcula con A de 16 bits para impedir que TAY copie un byte B residual.
- Cluster y Extended comparten un cursor y un contador guardado de $13. El cursor se reinicia cuando cambia $13 y al inicializar cada instancia. El recorrido ascendente mantiene el orden mientras no vuelva al principio. Al agotar el tramo final se revisa una vez el prefijo. Coincidir tras 256 frames todavía es posible si no se inicializó ninguna instancia nueva. El orden global con otros actores depende de la asignación del hack. La tabla de slots debe ser auditada y exclusiva durante la pasada; comprobar si Y está oculta no protege contra un escritor posterior. $FC fue un ejemplo, nunca se reservó por defecto.
- ResetOam200, NormalScreenFlags, FindOam200 y ValidateTile200 son rutinas PIXI compartidas. Se separó el camino de un tile del de varios y se agruparon los cambios de ancho para X/Y, con un ahorro estático de seis ciclos por tile en ese bloque. El contador multi-tile usa conteo real y salida por cero. El validador guarda el límite de recorte una sola vez. Aún no se midió el costo total por sprite ni se movió el recorte de ejes constantes fuera del bucle.
- La última suite completa antes de reubicar las rutinas pasó 3.472/3.472 en Mesen. La reorganización final ensambló tres variantes con Asar y dependencias declaradas en un fixture aparte. La suite original ahora aborta antes de Mesen porque usa rutas anteriores y carece de la nueva declaración de NormalScreenFlags. No se editaron sus archivos. Falta revalidar integración en la estructura nueva con autorización para actualizar el arnés, y probar una ROM real con actores simultáneos y SA-1.
