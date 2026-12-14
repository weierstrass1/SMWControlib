# Pruebas de dibujo de poses de Dyxen

**334 de 3.472 casos fallaron.** Se reprodujeron dos defectos de dibujo. Los cuatro ASM originales conservaron su SHA-256. Las pruebas ensamblan esos archivos directamente.

| Familia | Casos OAM | Fallos OAM | Imágenes comparadas | Imágenes distintas |
|---|---:|---:|---:|---:|
| Normal | 1.144 | 36 | 10 | 2 |
| Cluster | 1.149 | 147 | 10 | 1 |
| Extended | 1.149 | 147 | 10 | 1 |

## Normal pierde piezas visibles en los dos bordes horizontales

Con el origen en **(−72, 40)**, un tile de 16×16 con desplazamiento **(+72, −3)** debe aparecer entero en **(0, 37)**. Desaparece. Con el origen en **(320, 40)** y volteo horizontal, esa pieza debe aparecer en **(232, 37)**. También desaparece. En cada imagen faltaron 176 píxeles del patrón de prueba.

`DyxenDrawNormal` llama a `GetDrawInfo` antes de recorrer la pose. La versión de PIXI probada sale del dibujo si el origen X queda fuera de −64…319. Ambas poses tienen una pieza visible más allá de ese margen. [Entrada de dibujo](../../ASM/ExtraDefines/DyxenGraphics.asm#L10)

## Cluster y Extended escriben en la página OAM de otro sprite

Con el origen en **(0, −7)** y un tile constante de 16×16 desplazado **(−7, +5)**, la pieza empieza en **(−7, −2)**. Para el slot de prueba `$10`, el byte de tamaño y X alta debe valer `$03` en **`$0424`**. En ambas familias, Mesen detectó que se escribió `$03` en **`$0324`**, que pertenece a la posición X de otro sprite. En la comparación visual de la pose compuesta en **(−2, −1)** cambiaron 123 píxeles en cada familia.

La validación de Y negativa deja `$FF` en el byte alto del acumulador. Al calcular el índice OAM, `TYA` y los desplazamientos trabajan con A de 8 bits, pero `TAY` carga Y de 16 bits. Para el slot `$10`, Y queda en `$FF04`. La escritura indexada desde `$0420` alcanza el espejo de RAM de `$0324`. [Cálculo del índice y escritura](../../ASM/ExtraDefines/DyxenGraphics.asm#L206)

## Qué se comprobó

- **Geometría independiente.** La referencia parte de la forma de la pose, refleja cada rectángulo respecto del pivote y lo recorta contra 256×224. Compara posición, tamaño, número de tile, atributos y contenido de los slots ajenos.
- **Variantes.** Los casos cubren poses vacías, de una y de varias piezas, campos constantes y tabulados, tamaños 8×8 y 16×16, índices de tabla mayores que 255 y las 16 combinaciones de volteo global y local. Se probaron cámaras que cruzan páginas, coordenadas negativas, esquinas y poses completamente fuera de pantalla.
- **Disponibilidad de OAM.** En Cluster y Extended se probaron slots ocupados, un único hueco, lista llena, búsqueda desde el final, cursor fuera de rango y cambio de frame de 255 a 0.
- **Imagen.** Para 30 casos, Mesen renderizó primero la OAM producida por las rutinas y después una OAM construida desde la geometría esperada. Se comparó el cuadro completo con gráficos de prueba asimétricos. En las tres familias coincidieron las cuatro orientaciones de la pose centrada.

Se usó una ROM de prueba LoROM con Asar 1.91, Mesen 2.2.1 y las rutinas reales `GetDrawInfo` y `FinishOAMWrite` de PIXI de EssentialBaserom2. El banco de pruebas configuró cuatro slots y dos bytes de RAM propios. La ejecución de un nivel completo de SMW, su reparto de OAM entre actores, SA-1 y los límites de sprites por línea quedan fuera de esta medición. Para el formato OAM y la integración de SMW se consultaron el manual de SNES y el desensamblado del juego. [Manual de SNES](https://course.ece.cmu.edu/~ece545/F16/reports/F10_SNES.pdf) · [SMWDisX, banco 03](https://github.com/IsoFrieze/SMWDisX/blob/master/bank_03.asm)

## Repetir desde la raíz del repositorio

```powershell
python tests/dyxen/run.py --asar ../EssentialBaserom2/Patches/asar.exe --pixi-routines ../EssentialBaserom2/Pixi/routines --mesen ../../hacking/Mesen/Mesen.exe
```

La ROM se genera en una carpeta temporal. El programa imprime los fallos por familia y termina con código 1 cuando encuentra diferencias. [Ensamblado y ejecución](run.py) · [Casos y resultados esperados](poses.lua)
