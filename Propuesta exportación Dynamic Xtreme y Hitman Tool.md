# Exportar en los formatos actuales de Dynamic Xtreme y Hitman Tool

Generar los archivos desde las poses de Dyxen con **el mismo índice desde cero** en gráficos, dibujo y colisión. Mantener ese orden aunque una pose carezca de hitboxes. Un sprite estático necesita DrawInfo, pero usa sus gráficos SP y prescinde del DynamicInfo y del binario dinámico.

## Antes

`testwindows.extratToClick` rellena plantillas con tablas antiguas. La rama de exportación de código intenta acceder a la información dinámica incluso cuando el proyecto es estático.

```csharp
var dynamicInfo = File.ReadAllText(Path.Combine("ASM", "DynamicInfo.asm"))
    .Replace("dw >ressz.", t.Item2);
var drawInfo = File.ReadAllText(Path.Combine("ASM", "Drawinfo.asm"));
```

## Después

Preparar los recursos a partir de la misma lista de poses y escribirlos juntos. Las siguientes llamadas ilustran el flujo propuesto.

```csharp
var poses = PrepareExportPoses(frames, projectType);
WriteDrawInfo(path, name, poses);
WriteHitboxInfo(path, name, poses);
WriteHitmanProperties(path, name, properties);
if (projectType == ProjectType.Dynamic)
    WriteDynamicGraphicsAndInfo(path, name, poses);
```

### DynamicInfo y gráficos

```text
PosesGraphics:
Barril.bin

NumberOf16x16TilesPerPose:
.Pose0 1h
.Pose1 2q
```

La pose 0 tiene un bloque completo y dos 8×8 en la última mitad superior. La pose 1 tiene dos bloques y un cuarto. Usar `q`, `h` y `q3` para uno, dos o tres 8×8 restantes. Cada pose ocupa bloques consecutivos dentro del .bin fuente. El archivo se organiza en filas de ocho bloques, con las mitades separadas por 512 bytes, y se rellena al final a un múltiplo de 1.024 bytes, como exige el lector actual. No concatenar los archivos de transferencia DMA del exportador anterior.

Al reunir gráficos, reutilizar el mismo código de tile cuando el dibujo repite un gráfico para reconstruir una pose simétrica. Si el empaquetado cambia su posición, asignar el nuevo TileCode a todas sus referencias. Validar también poses que empiezan cerca del final de una fila de ocho bloques.

Agrupar las poses consecutivas con la misma declaración de bloques y sufijo. Por ejemplo, `.Pose2..6 4h` sustituye cinco líneas con el mismo tamaño. El lector de DynamicInfo de la copia local acepta índices individuales y rangos, pero su expresión regular aún rechaza `.Pose[0,2,5] 4h`. Para los índices separados, emitir líneas individuales hasta que el lector admita listas. La agrupación de metadatos conserva el orden y los gráficos de cada pose en el binario.

### DrawInfo

```text
Barril_Pose0:
.NumberOfTiles: 3
.TileCodes: $00,$02,$03
.Properties: $00,$00,$40
.XOffsets: $F8,$08,$10
.YOffsets: $F8,$00,$00
.Sizes: $02,$00,$00
```

El ejemplo dibuja un 16×16 y dos 8×8. El tercero usa volteo horizontal. Calcular los offsets respecto al origen del sprite en píxeles, con signo de 8 bits. Usar los códigos y la página gráfica SP correspondientes en el caso estático y añadir `.IsStatic`. Para el dinámico, los códigos apuntan al empaquetado nuevo de la pose. Validar el pivote comparando las posiciones que genera Dynamic Xtreme para los dos tamaños.

Si varias poses tienen el mismo bloque de dibujo exportado, escribirlo una sola vez. Usar `Barril_Pose2..6:` para un rango consecutivo y `Barril_Pose[0,3,7]:` para una lista separada. Comparar número de tiles, códigos, propiedades, tamaños, offsets, pivotes y modo estático o dinámico. Dos poses pueden compartir instrucciones de dibujo aunque sus píxeles sean distintos.

### HitboxInfo

```text
HitboxesPerPose:
    .Pose0 0
    .Pose1
    .Pose2 0

Hitbox0:
    .XOffset $FFF8
    .YOffset $FFF8
    .Width $10
    .Height $10
```

Exportar cajas rectangulares con sus dimensiones y offsets firmados de 16 bits. Las poses 0 y 2 comparten la caja y la 1 queda vacía. Deduplicar por geometría, pivotes y callbacks. Los puntos de interacción de Dyxen permanecen como datos del proyecto. Para emitir `.OnPlayerCollision` u otro callback, exigir un nombre de rutina de Hitman configurado explícitamente. Un nombre de acción local de Dyxen no identifica por sí solo una rutina instalada.

### Propiedades de Hitman

```json
{
  "Name": "Barril",
  "IsCustom": true,
  "Properties": []
}
```

El ejemplo corresponde a un sprite normal custom de PIXI que usa los valores por defecto. Agregar únicamente propiedades que el usuario configure. Por ejemplo, `SkipVanillaCarriedDraw` se puede asignar con `"01"` cuando el sprite implementa su propio dibujo al ir cargado. Asociar los archivos nuevos en el ASM generado mediante `;#incdyn`, `;#incdri`, `;#inchbi` y `;#inchmprop` según cada recurso. La inclusión de propiedades por sprite corresponde a un sprite normal de PIXI.

## Verificación

- Exportar la pose 0 de EyeRock y verificar que un bloque grande y dos pequeños produzcan `1h` y 192 bytes tras la conversión de Dynamic Xtreme.
- Probar una pose estática, una pose simétrica que repite un tile, una pose dinámica con más de ocho bloques y una sin cajas. Verificar que se conservan índices, tamaños, volteos y colores.
- Pasar los archivos por los lectores de ambas herramientas. Comprobar el orden de las poses, offsets negativos, JSON y enlaces relativos. Verificar por separado cómo representan los lectores una pose de dibujo vacía antes de decidir su salida.
- Comparar las versiones agrupada y expandida. Los lectores deben producir los mismos datos para cada índice. Probar rangos en ambos formatos y listas de índices separados en DrawInfo.

## Implementación y verificación

El ASM usa una tabla de IDs de dibujo indexada por el número de pose de Dyxen. Así, una sección como `Frame_Pose[0,2]:` conserva la correspondencia con la animación, los gráficos y las hitboxes aun cuando Dynamic Xtreme asigne los IDs internos en otro orden.

Las poses dinámicas vacías usan `0q` con un tile transparente, el tamaño mínimo que acepta Dynamic Xtreme. El ASM omite el dibujo de esas poses. Se corrigió el lector de Dynamic Xtreme para copiar correctamente los bloques que cruzan filas y aceptar bloques transparentes al final del último archivo de gráficos.

Se verificaron con los lectores locales cuatro casos sintéticos: pose mixta de 192 bytes, agrupación de poses no consecutivas con una pose vacía, sprite estático y gráficos que cruzan filas. También se comprobó el JSON de propiedades. Queda pendiente probar la inserción y ejecución en una ROM.
