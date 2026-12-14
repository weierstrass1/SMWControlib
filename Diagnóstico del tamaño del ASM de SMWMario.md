# Qué ocupa 737 líneas en el ASM de SMWMario

| Bloque | Líneas |
|---|---:|
| Includes, INIT, MAIN y SpriteCode | 83 |
| PoseManagement y restauración | 62 |
| LoadSection0, LoadSection1 y tablas gráficas | 77 |
| Solicitud dinámica y mantenimiento de hashes | 29 |
| Selección del orden de dibujo y offsets | 49 |
| Rutinas que llaman a DXDraw | 32 |
| Rutinas de animación | 72 |
| Tablas de animación | 333 |
| **Total** | **737** |

El export contiene 65 pasos de animación. Las tablas de animación ocupan el 45 % del archivo, con 144 etiquetas de bloque y 180 líneas de directivas. El proyecto tiene 37 animaciones, de las cuales se exportan las 36 que tienen pasos.

## Dónde reducir código

1. **Simplificar las tablas que la rutina usa.** Los 65 valores de `Times` son `$04`. El exportador puede emitir una carga inmediata y omitir la tabla si detecta que toda la duración es uniforme. En `Flips`, 64 pasos tienen cero y uno tiene uno. Los casos con una única excepción se pueden expresar como un valor por defecto más una comparación con el índice global del paso.
2. **Derivar el siguiente paso.** `NextPoses` describe un avance consecutivo y, en el último paso, vuelve a cero o se queda ahí. Guardar longitud y modo de reproducción por animación permite calcular eso en la rutina y conservar etiquetas para editar los bloques de poses. Los tres cambios apuntan a las 222 líneas actuales de `NextPoses`, `Times` y `Flips`. El ahorro neto dependerá del código y los datos que las sustituyan.
3. **Compartir la preparación de la carga.** `LoadSection0` y `LoadSection1` repiten la comprobación del valor ausente, la comparación del offset gráfico previo y la preparación del ID. Solo cambian la tabla, el ID base y el hash destino. Revisaría cuánto se puede compartir manteniendo la restauración de hashes si falla una carga.

El bloque de orden conserva 49 líneas y ya había perdido el despacho por punteros y las ramas por plataforma. El ahorro más grande está en las tablas y en la preparación repetida de la carga.
