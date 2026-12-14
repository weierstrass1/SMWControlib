# DKC2Klobber

`Head.asm` es el sprite normal que registra PIXI mediante `Head.json`. Coloca la carpeta junto a los demás sprites, de modo que `../NormalSpriteDefines.asm` resuelva al archivo de Dynamic Xtreme. Conserva las carpetas `DynamicXtreme` y `HitmanTool` junto a `Head.asm`.

## Versiones

La versión se lee del nibble bajo de `ExtraByte1`.

| Valor | Barril | Contexto Hitman | Altura de la cabeza |
|---|---|---|---:|
| `$0` | Normal | NormalBarrel | +3 px |
| `$1` | Madera verde | WeakBarrel | +3 px |
| `$2` | Calavera | SkullBarrel | 0 px |
| `$3` | Metal | SteelBarrel | +6 px |
| `$4` | Oil | OilBarrel | 0 px |
| `$5` | TNT | TNTBarrel | +3 px |
| `$6` | Normal (muerte) | NormalBarrel | +3 px |

Los valores `$7` a `$F` usan Normal. La variante `$6` inicia la animación 4 del export de Head, que muestra la pose maestra 25. Se selecciona al crear el sprite.

## Correspondencia

La cabeza dirige las 26 poses. El barril y los dos pies usan tablas de correspondencia propias. El dibujo usa los desplazamientos X por pose de ambos pies y espeja esos desplazamientos al voltear horizontalmente. La cabeza usa su desplazamiento Y por barril. En Hitman ese desplazamiento ya está aplicado a la cabeza y se selecciona el contexto del barril más la última pose cargada.

Cada pose del barril tiene un solo bloque dinámico. La versión indexa las tablas de ID base de carga, ID base de dibujo y contexto Hitman. La pose maestra selecciona el offset dentro de cada base. La carga conserva los cuatro hashes de la última pose completa si Dynamic Xtreme rechaza una solicitud.

Cabeza y pies comparten `!Palette`. El barril usa un segundo slot de paleta, cuyo contenido depende de la versión. Los colores de los barriles que se exportaron con paleta fija se reconstruyeron a partir de sus PNG. Los índices gráficos utilizados coincidieron con los colores BGR555 de origen en las muestras de píxeles comparadas.

El código reserva `!SpriteMiscTable13` a `!SpriteMiscTable17` para `FrontFootLastPoseHashIndex`, `BackFootLastPoseHashIndex`, `BarrelLastPoseHashIndex`, `BarrelLastVersion` y `BarrelPalette`. Head usa `!PoseIndex`, `!LastPoseIndex` y `!LastPoseHashIndex`. La instalación necesita las tablas adicionales de Dynamic Xtreme, las rutinas PIXI de Dynamic Xtreme y los callbacks de Hitman `CheckBounce` y `CheckPlayerIsAbove`.

Se compararon los bytes gráficos SNES, la geometría y el orden de los tiles con los seis exports originales. Se comprobó el ensamblado de las ramas SA-1 y LoROM con Asar, las macros reales de carga y dibujo, y sustitutos para las llamadas externas. Falta insertar el paquete y probarlo en una ROM del proyecto.
