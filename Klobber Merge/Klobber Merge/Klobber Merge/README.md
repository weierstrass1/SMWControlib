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

La carga de una pose conserva los hashes de la última pose completa si Dynamic Xtreme rechaza una solicitud. Cada variante reutiliza los bloques gráficos que generó Dyxen para su barril, incluido su orden de dibujo interno.

El código reserva `!SpriteMiscTable13` a `!SpriteMiscTable25`. La instalación necesita las tablas adicionales de Dynamic Xtreme, las rutinas PIXI de Dynamic Xtreme y los callbacks de Hitman `CheckBounce` y `CheckPlayerIsAbove`.

Se comprobó el ensamblado de las ramas SA-1 y LoROM con Asar, las macros reales de carga y dibujo, y sustitutos para las llamadas externas. Falta insertar el paquete y probarlo en una ROM del proyecto.
