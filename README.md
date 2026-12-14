# SMWControlib

## Instalar la librería standalone de Dyxen en PIXI

La opción **Standalone** exporta el ASM de un sprite estático y su archivo `Dyxen/<Nombre>Poses.asm`. Conserva esa ruta relativa al instalar el sprite. La librería es compartida y se instala una vez por proyecto de PIXI.

1. Copia [DyxenGraphics.asm](ASM/ExtraDefines/DyxenGraphics.asm) a `PIXI/asm/ExtraDefines/` y la carpeta [Dyxen](ASM/Routines/Dyxen) a `PIXI/routines/`. Conserva la subcarpeta `Dyxen`. PIXI 1.40 o posterior agrega su nombre al nombre de cada rutina, por ejemplo `routines/Dyxen/NormalScreenFlags.asm` se llama como `%DyxenNormalScreenFlags()`.
2. Para **Cluster** o **Extended**, copia también [DyxenOamConfig.asm](ASM/ExtraDefines/DyxenOamConfig.asm) a `PIXI/asm/ExtraDefines/`.
3. En la copia de `DyxenOamConfig.asm` de tu hack, asigna dos bytes distintos de FreeRAM y enumera los offsets disponibles de `$0200` en orden ascendente. Verifica que sus entradas estén reservadas para Dyxen en los niveles donde se usarán. Normal usa el OAM que le asigna PIXI.

Si ya usabas una exportación anterior que traía `DyxenLibrary/`, instala la versión de `ASM/` y pasa a `DyxenOamConfig.asm` los valores de tu instalación.
