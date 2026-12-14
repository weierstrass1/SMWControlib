# Lectura línea por línea del ASM standalone

> Esta guía registra la versión revisada antes de separar el reinicio de la búsqueda. El fallo de Z descrito abajo ya se corrigió en el ASM actual y los números de línea corresponden a la versión anterior.

La guía sigue los números de línea de los archivos actuales. Se omiten líneas en blanco. Los `if`, `else` y `endif` se resuelven al ensamblar. Los branches forman parte de la ejecución en la SNES.

**Hallazgo:** en `DyxenOam200`, `CMP #$F0` compara la Y del slot. El `PLX` inmediatamente posterior modifica Z y `BEQ ?.Free` termina probando el índice restaurado. Esto puede aceptar un slot ocupado en el índice 0 o rechazar slots libres en los demás índices. En la guía están marcadas las líneas 236–238. El ASM queda intacto en esta revisión.

El flujo Normal es preparar coordenadas → elegir variante → escribir en $0300 → finalizar con PIXI. Cluster y Extended calculan el origen → validan cada tile → piden un slot → escriben en $0200.


## DyxenGraphics.asm · Entradas, origen y selección de volteo

| Línea | Código | Qué hace |
|---:|---|---|
| 1 | `; Install once and include from PIXI's shared headers.` | Comentario de instalación o contrato. |
| 2 | `; A/X/Y are 8-bit at entry and exit. X is the sprite slot.` | Comentario de instalación o contrato. |
| 3 | `macro DyxenDrawNormal(count, tile, prop, size, px, py, fx, fy)` | Declara la entrada Normal y sus ocho parámetros. |
| 4 | `if not(stringsequal("<count>", "0"))` | Si el conteo fijo es cero, Asar omite GetDrawInfo. |
| 5 | `%GetDrawInfo()` | PIXI entrega el índice OAM en Y y las coordenadas en $00/$01. Puede salir temprano de Draw. |
| 6 | `endif` | Cierra la condición de Asar. |
| 7 | `%DyxenSelectDraw(0, <count>, <tile>, <prop>, <size>, <px>, <py>, <fx>, <fy>)` | Reenvía los parámetros al dibujador de $0300. |
| 8 | `endmacro` | Cierra la macro. |
| 10 | `macro DyxenDrawCluster(count, tile, prop, size, px, py, fx, fy)` | Declara la entrada Cluster. |
| 11 | `%DyxenScreenPosition("!cluster_x_low,x", "!cluster_x_high,x", $1A, $00)` | Calcula X de pantalla como posición menos cámara X. |
| 12 | `%DyxenScreenPosition("!cluster_y_low,x", "!cluster_y_high,x", $1C, $02)` | Calcula Y de pantalla como posición menos cámara Y. |
| 13 | `%DyxenSelectDraw(1, <count>, <tile>, <prop>, <size>, <px>, <py>, <fx>, <fy>)` | Selecciona el dibujador de $0200. |
| 14 | `endmacro` | Cierra la macro. |
| 16 | `macro DyxenDrawExtended(count, tile, prop, size, px, py, fx, fy)` | Declara la entrada Extended. |
| 17 | `%DyxenScreenPosition("!extended_x_low,x", "!extended_x_high,x", $1A, $00)` | Calcula X con las tablas de Extended. |
| 18 | `%DyxenScreenPosition("!extended_y_low,x", "!extended_y_high,x", $1C, $02)` | Calcula Y con las tablas de Extended. |
| 19 | `%DyxenSelectDraw(1, <count>, <tile>, <prop>, <size>, <px>, <py>, <fx>, <fy>)` | Selecciona el dibujador de $0200. |
| 20 | `endmacro` | Cierra la macro. |
| 22 | `macro DyxenScreenPosition(low, high, camera, dest)` | Declara la macro y sus parámetros de ensamblado. |
| 23 | `LDA <high>` | Carga el byte alto de la posición. |
| 24 | `XBA` | Mueve ese byte a B, la parte alta de A. |
| 25 | `LDA <low>` | Carga la parte baja de la posición. |
| 26 | `REP #$20` | Amplía A a 16 bits para reunir los dos bytes. |
| 27 | `SEC` | Fija Carry para restar sin préstamo inicial. |
| 28 | `SBC <camera>` | Resta la posición de cámara. |
| 29 | `STA <dest>` | Guarda la coordenada de pantalla de 16 bits. |
| 30 | `SEP #$20` | Devuelve A a 8 bits. |
| 31 | `endmacro` | Cierra la macro. |
| 33 | `; Position values are immediates. s selects the corresponding table.` | Comentario de instalación o contrato. |
| 34 | `; n in fx/fy means the axis cannot flip.` | Comentario de instalación o contrato. |
| 35 | `macro DyxenSelectDraw(page, count, tile, prop, size, px, py, fx, fy)` | Declara la macro y sus parámetros de ensamblado. |
| 36 | `?Select:` | Etiqueta local que identifica el bloque o punto de llegada. |
| 37 | `if not(stringsequal("<count>", "0"))` | Solo dibuja si puede haber tiles. |
| 38 | `if not(stringsequal("<fx>", "n")) \|\| not(stringsequal("<fy>", "n"))` | Solo emite selección de flip si algún eje lo usa. |
| 39 | `LDA !FlipState,x` | Lee el byte que guarda ambos volteos. |
| 40 | `LSR #2` | Desplaza los bits locales 4/5 a las posiciones globales 2/3. |
| 41 | `EOR !FlipState,x` | Aplica XOR con el valor original. Solo interesan los bits 2/3. |
| 42 | `if not(stringsequal("<fx>", "n")) && not(stringsequal("<fy>", "n"))` | Emite la rama de dos ejes si ambos se admiten. |
| 43 | `AND #$0C` | Conserva los dos bits efectivos. |
| 44 | `BNE +` | Si hay flip, cruza el salto a Normal. |
| 45 | `JMP ?.Normal` | Salta a la orientación normal. |
| 46 | `+` | Continúa con el despacho de orientaciones. |
| 47 | `CMP #$04` | Comprueba si solo está activo X. |
| 48 | `BEQ +` | En ese caso entra al bloque X. |
| 49 | `JMP ?.CheckY` | En otro caso comprueba Y. |
| 50 | `+` | Entrada del bloque X. |
| 51 | `%DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <fx>, <py>, XOffsetFlip, YOffset, $40)` | Dibuja con XOffsetFlip y YOffset normal. $40 representa flip X. |
| 52 | `JMP ?.Done` | Sale del selector. |
| 53 | `?.CheckY` | Punto donde se distingue Y de XY. |
| 54 | `CMP #$08` | Comprueba si solo está activo Y. |
| 55 | `BEQ +` | En ese caso entra al bloque Y. |
| 56 | `JMP ?.FlipBoth` | El caso restante es XY. |
| 57 | `+` | Entrada del bloque Y. |
| 58 | `%DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <px>, <fy>, XOffset, YOffsetFlip, $80)` | Usa XOffset normal, YOffsetFlip y máscara $80. |
| 59 | `JMP ?.Done` | Sale del selector. |
| 60 | `?.FlipBoth` | Entrada del caso XY. |
| 61 | `%DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <fx>, <fy>, XOffsetFlip, YOffsetFlip, $C0)` | Usa ambas tablas reflejadas y máscara $C0. |
| 62 | `JMP ?.Done` | Sale del selector. |
| 63 | `elseif not(stringsequal("<fx>", "n"))` | Selección de ensamblado para solo X. |
| 64 | `AND #$04` | Aísla el bit X. |
| 65 | `BNE +` | Si X está activo entra al bloque reflejado. |
| 66 | `JMP ?.Normal` | Si X está apagado usa Normal. |
| 67 | `+` | Entrada del cuerpo con flip X. |
| 68 | `%DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <fx>, <py>, XOffsetFlip, YOffset, $40)` | Dibuja con XOffsetFlip y máscara $40. |
| 69 | `JMP ?.Done` | Sale del selector. |
| 70 | `else` | Selección de ensamblado para solo Y. |
| 71 | `AND #$08` | Aísla el bit Y. |
| 72 | `BNE +` | Si Y está activo entra al bloque reflejado. |
| 73 | `JMP ?.Normal` | Si Y está apagado usa Normal. |
| 74 | `+` | Entrada del cuerpo con flip Y. |
| 75 | `%DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <px>, <fy>, XOffset, YOffsetFlip, $80)` | Usa YOffsetFlip y máscara $80. |
| 76 | `JMP ?.Done` | Sale del selector. |
| 77 | `endif` | Cierra la selección de ensamblado. |
| 78 | `endif` | Cierra la selección de ensamblado. |
| 79 | `?.Normal` | Etiqueta local que identifica el bloque o punto de llegada. |
| 80 | `%DyxenDrawTiles(<page>, <count>, <tile>, <prop>, <size>, <px>, <py>, XOffset, YOffset, $00)` | Continúa el bloque descrito arriba. |
| 81 | `?.Done` | Etiqueta local que identifica el bloque o punto de llegada. |
| 82 | `endif` | Cierra la selección de ensamblado. |
| 83 | `endmacro` | Cierra la macro. |

## DyxenGraphics.asm · Preparación de pose y dibujo

| Línea | Código | Qué hace |
|---:|---|---|
| 85 | `macro DyxenDrawTiles(page, count, tile, prop, size, px, py, xt, yt, flip)` | Declara la macro y sus parámetros de ensamblado. |
| 86 | `?Draw:` | Etiqueta local que identifica el bloque o punto de llegada. |
| 87 | `if not(stringsequal("<count>", "1")) \|\| stringsequal("<tile>", "s") \|\| stringsequal("<prop>", "s") \|\| stringsequal("<size>", "s") \|\| stringsequal("<px>", "s") \|\| stringsequal("<py>", "s")` | Determina si X debe indexar datos. Si hay un solo tile y todos sus campos son fijos, no necesita la pose. |
| 88 | `LDA !PoseIndex,x` | Lee el índice de pose del sprite. |
| 89 | `PHX` | Apila X de 8 bits para recuperar luego el slot original. |
| 90 | `if not(stringsequal("<count>", "1")) \|\| <page> != 0` | Selecciona índices de 16 bits para varias entradas o $0200. |
| 91 | `REP #$30` | Amplía A, X e Y. |
| 92 | `AND.w #$00FF` | Limpia el byte alto previo de A. |
| 93 | `endif` | Cierra la condición de ancho. |
| 94 | `TAX` | X pasa a indexar la pose. |
| 95 | `SEP #$20` | A vuelve a 8 bits para los datos por tile. |
| 96 | `elseif <page> != 0` | Variante $0200 sin lecturas de tabla. |
| 97 | `PHX` | Preserva igual el slot X. |
| 98 | `REP #$10` | Amplía X/Y para el cuerpo $0200. |
| 99 | `endif` | Cierra la selección de ensamblado. |
| 101 | `if not(stringsequal("<count>", "1"))` | Emite la preparación del bucle salvo en la variante de un tile. |
| 102 | `if stringsequal("<count>", "s")` | Comprueba si el conteo viene de una tabla. |
| 103 | `LDA PoseTileCounts,x` | Lee el número de tiles de la pose actual. |
| 104 | `BNE +` | Continúa si hay tiles. |
| 105 | `JMP ?.Restore` | Para una pose vacía salta a recuperar el slot original. |
| 106 | `+` | Continúa para una pose con datos. |
| 107 | `else` | Alternativa de conteo fijo. |
| 108 | `LDA.b #<count>` | Carga el conteo inmediato. |
| 109 | `endif` | Cierra la elección tabla/inmediato. |
| 110 | `DEC A` | Convierte el conteo a cantidad menos uno. |
| 111 | `STA $06` | Guarda el valor original para FinishOAMWrite. |
| 112 | `STA $07` | Guarda la copia que se decrementa durante el dibujo. |
| 114 | `REP #$20` | Amplía A para indexar palabras. |
| 115 | `TXA` | Copia el índice de pose a A. |
| 116 | `ASL A` | Multiplica por dos para leer PoseStarts. |
| 117 | `TAX` | Usa el índice de bytes de PoseStarts. |
| 118 | `LDA PoseStarts,x` | Lee el índice del primer tile. |
| 119 | `TAX` | X pasa a indexar los tiles de la pose. |
| 120 | `if <page> == 0` | Abre la prueba de límite de $0300. |
| 121 | `LDA $06` | Carga tiles menos uno. |
| 122 | `AND.w #$00FF` | Descarta el byte alto vecino leído con A de 16 bits. |
| 123 | `ASL #2` | Multiplica por cuatro, el tamaño de una entrada OAM. |
| 124 | `STA $0A` | Guarda la distancia a la última entrada. |
| 125 | `TYA` | Lee el offset OAM inicial. |
| 126 | `CLC` | Limpia Carry. |
| 127 | `ADC $0A` | Calcula el offset OAM de la última entrada. |
| 128 | `CMP.w #$0100` | Rechaza si la última entrada sale de la página. |
| 129 | `SEP #$20` | Vuelve a A de 8 bits y conserva Carry. |
| 130 | `BCC +` | Si cabe, continúa. |
| 131 | `JMP ?.Restore` | Si se desborda, sale antes de escribir. |
| 132 | `+` | Inicio del camino que cabe en la página. |
| 133 | `else` | Para $0200 no aplica ese límite por rango consecutivo. |
| 134 | `SEP #$20` | Restaura A de 8 bits. |
| 135 | `endif` | Cierra la selección de ensamblado. |
| 136 | `endif` | Cierra la selección de ensamblado. |
| 138 | `if <page> == 0` | Normal usa coordenadas bajas en $00 y $01. |
| 139 | `%DyxenConstantOffset(<px>, $00, 0)` | Si X es constante, suma su offset una vez. |
| 140 | `%DyxenConstantOffset(<py>, $01, 0)` | Hace lo mismo para Y. |
| 141 | `else` | Cluster y Extended guardan orígenes de 16 bits. |
| 142 | `%DyxenConstantOffset(<px>, $00, 1)` | Prepara el origen X en $00–$01. |
| 143 | `%DyxenConstantOffset(<py>, $02, 1)` | Prepara el origen Y en $02–$03. |
| 144 | `endif` | Cierra la selección de ensamblado. |
| 146 | `if not(stringsequal("<prop>", "s"))` | Si el atributo es fijo, puede calcularse una vez. |
| 147 | `if (<prop>^<flip>) != 0` | Si atributo XOR flip vale cero, basta con $64. |
| 148 | `LDA $64` | Carga las propiedades base del juego. |
| 149 | `ORA.b #(<prop>^<flip>)` | Incorpora atributo fijo y orientación. |
| 150 | `STA $0E` | Guarda el atributo que reutiliza todo el bucle. |
| 151 | `endif` | Cierra la selección de ensamblado. |
| 152 | `endif` | Cierra la selección de ensamblado. |
| 154 | `?.Tile` | Inicio del dibujo de un tile. |
| 155 | `if <page> == 0` | Selecciona el cuerpo Normal. |
| 156 | `%DyxenWritePosition(<px>, $00, <xt>, $0300)` | Escribe X en el primer byte OAM. |
| 157 | `%DyxenWritePosition(<py>, $01, <yt>, $0301)` | Escribe Y en el segundo. |
| 158 | `%DyxenLoadTileField(<tile>, Tiles)` | Carga el tile code fijo o desde tabla. |
| 159 | `STA $0302\|!addr,y` | Escribe el tile code. |
| 160 | `%DyxenProperties(<prop>, <flip>)` | Carga el atributo final. |
| 161 | `STA $0303\|!addr,y` | Escribe el atributo. |
| 162 | `if stringsequal("<size>", "s")` | Solo escribe tamaños por tile si son mixtos. |
| 163 | `PHY` | Preserva el offset OAM. |
| 164 | `TYA` | Copia el offset a A. |
| 165 | `LSR #2` | Divide entre cuatro para obtener el número de entrada. |
| 166 | `TAY` | Y pasa a indexar el espejo de tamaños. |
| 167 | `LDA Sizes,x` | Lee el tamaño del tile actual. |
| 168 | `STA $0460\|!addr,y` | Guarda el tamaño para la finalización de PIXI. |
| 169 | `PLY` | Recupera el offset OAM. |
| 170 | `endif` | Cierra tamaños mixtos. |
| 171 | `else` | Cuerpo de Cluster y Extended. |
| 172 | `%DyxenLoadTileField(<size>, Sizes)` | Carga el tamaño fijo o desde tabla. |
| 173 | `STA $0F` | Guárdalo en el scratch del validador. |
| 174 | `%DyxenTileCoordinate(<px>, $00, <xt>, $04)` | Calcula la X completa en $04–$05. |
| 175 | `%DyxenTileCoordinate(<py>, $02, <yt>, $08)` | Calcula la Y completa en $08–$09. |
| 176 | `%DyxenValidateTile200()` | Llama al validador. Carry activo indica que el tile cruza la pantalla. |
| 177 | `BCS +` | Si es visible, pasa a la reserva. |
| 178 | `JMP ?.Next` | Si queda fuera, avanza sin pedir slot. |
| 179 | `+` | Inicio de la compra de una entrada visible. |
| 181 | `PHX` | Apila el índice de datos de 16 bits. |
| 182 | `SEP #$10` | Adapta los índices a 8 bits para el asignador. |
| 183 | `CLC` | Selecciona el modo de reserva mediante Carry limpio. |
| 184 | `%DyxenOam200()` | El asignador devuelve el offset en Y si Carry queda activo. |
| 185 | `REP #$10` | Restaura índices de 16 bits. El offset de Y era de 8 bits. |
| 186 | `PLX` | Recupera el índice de datos. PLX conserva Carry. |
| 187 | `BCS +` | Si se obtuvo entrada, escribe. |
| 188 | `JMP ?.Restore` | Si se agotaron los slots, termina el dibujo. |
| 189 | `+` | Inicio de las escrituras OAM. |
| 191 | `LDA $04` | Lee X baja. |
| 192 | `STA $0200\|!addr,y` | Escribe X en $0200. |
| 193 | `LDA $08` | Lee Y baja. |
| 194 | `STA $0201\|!addr,y` | Escribe Y en $0201. |
| 195 | `%DyxenLoadTileField(<tile>, Tiles)` | Carga el tile code. |
| 196 | `STA $0202\|!addr,y` | Escribe el tile code en $0202. |
| 197 | `%DyxenProperties(<prop>, <flip>)` | Calcula atributos. |
| 198 | `STA $0203\|!addr,y` | Escribe los atributos en $0203. |
| 200 | `TYA` | Copia el offset OAM a A. |
| 201 | `LSR #2` | Divide por cuatro para obtener el número de entrada. |
| 202 | `TAY` | Y indexa el espejo de bits altos. |
| 203 | `LDA $05` | Lee X alta. |
| 204 | `AND #$01` | Conserva el bit 8 de X. |
| 205 | `ORA $0F` | Agrega el bit de tamaño. |
| 206 | `STA $0420\|!addr,y` | Escribe tamaño y X alta en $0420. |
| 207 | `endif` | Cierra la selección de ensamblado. |
| 209 | `?.Next` | Punto de avance aunque el tile anterior estuviera oculto. |
| 210 | `if not(stringsequal("<count>", "1"))` | Un sprite de un tile no emite el bucle. |
| 211 | `if <page> == 0` | Solo Normal necesita avanzar un puntero OAM consecutivo. |
| 212 | `INY #4` | Avanza cuatro bytes, al siguiente slot Normal. |
| 213 | `endif` | Cierra la selección de mapa. |
| 214 | `INX` | Pasa al dato del siguiente tile. |
| 215 | `DEC $07` | Decrementa el contador. |
| 216 | `BMI +` | Si llegó a $FF, termina. |
| 217 | `JMP ?.Tile` | Si quedan tiles, vuelve al cuerpo. |
| 218 | `+` | Salida del bucle. |
| 219 | `endif` | Cierra la selección de ensamblado. |
| 221 | `if <page> == 0` | Solo Normal usa FinishOAMWrite. |
| 222 | `%DyxenRestoreDrawX(<page>, <count>, <tile>, <prop>, <size>, <px>, <py>)` | Recupera en X el slot del sprite para PIXI. |
| 223 | `if stringsequal("<count>", "1")` | Determina el valor que pasa en A. |
| 224 | `LDA #$00` | Para un tile pasa cero. |
| 225 | `else` | Caso de varios tiles. |
| 226 | `LDA $06` | Recupera la cantidad de tiles menos uno. |
| 227 | `endif` | Cierra la elección del valor A. |
| 228 | `if stringsequal("<size>", "s")` | Determina el valor que pasa en Y. |
| 229 | `LDY #$FF` | $FF indica tamaños individuales. |
| 230 | `else` | Caso de tamaño fijo. |
| 231 | `LDY.b #<size>` | Pasa 0 para 8×8 o 2 para 16×16. |
| 232 | `endif` | Cierra la elección de tamaño. |
| 233 | `%FinishOAMWrite()` | Delega a PIXI los bits altos y recorte de Normal. |
| 234 | `if not(stringsequal("<count>", "1"))` | La variante multi-tile tiene una salida de error separada. |
| 235 | `BRA ?.End` | Evita restaurar X por segunda vez en el camino exitoso. |
| 236 | `endif` | Cierra la salida de varios tiles. |
| 237 | `endif` | Cierra la finalización Normal. |
| 238 | `?.Restore` | Punto de salida que todavía debe recuperar X. |
| 239 | `if <page> != 0 \|\| not(stringsequal("<count>", "1"))` | Restringe la restauración a las variantes que la necesitan aquí. |
| 240 | `%DyxenRestoreDrawX(<page>, <count>, <tile>, <prop>, <size>, <px>, <py>)` | Equilibra la pila y restaura los índices. |
| 241 | `endif` | Cierra la salida alternativa. |
| 242 | `?.End` | Punto común de fin. |
| 243 | `endmacro` | Cierra la macro. |

## DyxenGraphics.asm · Macros auxiliares

| Línea | Código | Qué hace |
|---:|---|---|
| 245 | `macro DyxenRestoreDrawX(page, count, tile, prop, size, px, py)` | Declara la macro y sus parámetros de ensamblado. |
| 246 | `if <page> != 0 \|\| not(stringsequal("<count>", "1"))` | Selecciona las variantes que ampliaron X/Y. |
| 247 | `SEP #$10` | Vuelve al ancho con el que se apiló originalmente el slot. |
| 248 | `endif` | Cierra el ajuste de ancho. |
| 249 | `if <page> != 0 \|\| not(stringsequal("<count>", "1")) \|\| stringsequal("<tile>", "s") \|\| stringsequal("<prop>", "s") \|\| stringsequal("<size>", "s") \|\| stringsequal("<px>", "s") \|\| stringsequal("<py>", "s")` | Repite la condición que determina si hubo PHX. |
| 250 | `PLX` | Recupera X de 8 bits. |
| 251 | `endif` | Cierra la selección de ensamblado. |
| 252 | `endmacro` | Cierra la macro. |
| 254 | `macro DyxenConstantOffset(value, origin, wide)` | Declara la macro y sus parámetros de ensamblado. |
| 255 | `if not(stringsequal("<value>", "0")) && not(stringsequal("<value>", "s"))` | Emite suma únicamente con offset fijo distinto de cero. |
| 256 | `if <wide>` | Elige entre coordenadas de 8 y 16 bits. |
| 257 | `REP #$20` | Amplía A para la coordenada completa. |
| 258 | `LDA <origin>` | Lee el origen. |
| 259 | `CLC` | Limpia Carry. |
| 260 | `ADC.w #(<value>&$FFFF)` | Suma el offset fijo como word. |
| 261 | `else` | Para Normal basta con el byte bajo. |
| 262 | `LDA <origin>` | Lee el origen bajo. |
| 263 | `CLC` | Limpia Carry. |
| 264 | `ADC.b #(<value>&$FF)` | Suma el offset como byte. |
| 265 | `endif` | Cierra la elección de ancho. |
| 266 | `STA <origin>` | Guarda el origen ajustado. |
| 267 | `if <wide>` | Si se amplió A, hay que restaurarlo. |
| 268 | `SEP #$20` | Restaura A a 8 bits. |
| 269 | `endif` | Cierra la selección de ensamblado. |
| 270 | `endif` | Cierra la selección de ensamblado. |
| 271 | `endmacro` | Cierra la macro. |
| 273 | `macro DyxenWritePosition(value, origin, table, oam)` | Declara la macro y sus parámetros de ensamblado. |
| 274 | `LDA <origin>` | Carga el origen de pantalla del eje. |
| 275 | `if stringsequal("<value>", "s")` | Solo un campo variable requiere sumar un offset de tabla. |
| 276 | `CLC` | Limpia Carry. |
| 277 | `ADC <table>,x` | Suma el offset del tile actual. |
| 278 | `endif` | Cierra la suma condicional. |
| 279 | `STA <oam>\|!addr,y` | Escribe la coordenada en la entrada Normal. |
| 280 | `endmacro` | Cierra la macro. |
| 282 | `macro DyxenLoadTileField(value, table)` | Declara la macro y sus parámetros de ensamblado. |
| 283 | `if stringsequal("<value>", "s")` | Elige tabla o inmediato para el campo. |
| 284 | `LDA <table>,x` | Lee el campo de este tile. |
| 285 | `else` | Variante constante. |
| 286 | `LDA.b #<value>` | Carga ese valor directo. |
| 287 | `endif` | Cierra la elección. |
| 288 | `endmacro` | Cierra la macro. |
| 290 | `macro DyxenProperties(value, flip)` | Declara la macro y sus parámetros de ensamblado. |
| 291 | `if stringsequal("<value>", "s")` | Distingue atributos variables de fijos. |
| 292 | `LDA Properties,x` | Lee el atributo base de este tile. |
| 293 | `if <flip> != 0` | Comprueba si la orientación agrega un flip. |
| 294 | `EOR.b #<flip>` | Invierte los bits 6/7 solicitados. |
| 295 | `endif` | Cierra la operación de flip. |
| 296 | `ORA $64` | Combina el resultado con las propiedades base de SMW. |
| 297 | `else` | Usa la ruta de atributo fijo. |
| 298 | `if (<value>^<flip>) == 0` | Comprueba si atributo y flip combinados dan cero. |
| 299 | `LDA $64` | Si dan cero, usa directamente $64. |
| 300 | `else` | Si dan un valor distinto, ya se preparó antes. |
| 301 | `LDA $0E` | Carga el atributo precalculado. |
| 302 | `endif` | Cierra la selección de ensamblado. |
| 303 | `endif` | Cierra la selección de ensamblado. |
| 304 | `endmacro` | Cierra la macro. |
| 306 | `macro DyxenTileCoordinate(value, origin, table, dest)` | Declara la macro y sus parámetros de ensamblado. |
| 307 | `REP #$20` | Amplía A para producir una coordenada de 16 bits. |
| 308 | `if stringsequal("<value>", "s")` | Comprueba si el offset se lee desde una tabla. |
| 309 | `LDA <table>,x` | Lee un word que contiene el byte de offset y un byte vecino. |
| 310 | `AND.w #$00FF` | Descarta el byte vecino. |
| 311 | `EOR.w #$0080` | Aplica el sesgo para extender el signo. |
| 312 | `SEC` | Fija Carry para la resta. |
| 313 | `SBC.w #$0080` | Resta el sesgo y obtiene un word con signo. |
| 314 | `CLC` | Limpia Carry para la suma de posición. |
| 315 | `ADC <origin>` | Suma el origen de pantalla. |
| 316 | `else` | Caso de offset fijo o cero. |
| 317 | `LDA <origin>` | Lee el origen ajustado de antemano. |
| 318 | `endif` | Cierra la selección. |
| 319 | `STA <dest>` | Guarda la coordenada para el validador. |
| 320 | `SEP #$20` | Restaura A a 8 bits. |
| 321 | `endmacro` | Cierra la macro. |

## DyxenValidateTile200.asm · Recorte por posición

| Línea | Código | Qué hace |
|---:|---|---|
| 1 | `; A is 8-bit. $04/$08 are signed screen X/Y words; $0F is OAM size (0 or 2).` | Documenta el tamaño de A y el scratch de entrada. |
| 2 | `; C set if any part of the tile is visible. Preserves X, Y and the coordinates.` | Define qué devuelve Carry y qué se conserva. |
| 3 | `?main:` | Entrada de la rutina PIXI. |
| 4 | `REP #$20` | Amplía A a 16 bits. |
| 5 | `LDA.w #$FFF9` | Prepara −7 para un tile de 8 píxeles. |
| 6 | `STA $0A` | Guarda el límite negativo. |
| 7 | `LDA $0F` | Lee el tamaño. |
| 8 | `AND.w #$0002` | Aísla el bit de 16×16. |
| 9 | `BEQ +` | Si el tile es 8×8 mantiene −7. |
| 10 | `LDA.w #$FFF1` | Prepara −15 para un tile de 16 píxeles. |
| 11 | `STA $0A` | Guarda el nuevo límite. |
| 12 | `+` | Continúa con el límite listo. |
| 13 | `LDA $04` | Carga X. |
| 14 | `CMP.w #$0100` | Comprueba X contra 256. |
| 15 | `BCC +` | Si está entre 0 y 255 pasa a Y. |
| 16 | `CMP $0A` | Si no, comprueba el límite negativo. |
| 17 | `BCC ?.Hidden` | Rechaza X demasiado lejos. |
| 18 | `+` | Inicio de la comprobación de Y. |
| 19 | `LDA $08` | Carga Y. |
| 20 | `CMP.w #$00E0` | Comprueba Y contra 224. |
| 21 | `BCC ?.Visible` | Si está entre 0 y 223 acepta. |
| 22 | `CMP $0A` | Si no, comprueba el límite superior negativo. |
| 23 | `BCC ?.Hidden` | Rechaza Y demasiado lejos. |
| 24 | `?.Visible` | Salida visible. |
| 25 | `SEP #$20` | Restaura A de 8 bits. |
| 26 | `SEC` | Marca visible. |
| 27 | `RTL` | Retorna al llamador. |
| 29 | `?.Hidden` | Salida oculta. |
| 30 | `SEP #$20` | Restaura A de 8 bits. |
| 31 | `CLC` | Marca invisible. |
| 32 | `RTL` | Retorna al llamador. |

## StandaloneGraphicsExport.cs · Plantilla de DyxenOam200.asm

| Línea | Código | Qué hace |
|---:|---|---|
| 168 | `; Install once in PIXI/routines and configure two shared free RAM bytes.` | Indica dónde instalar la rutina. |
| 169 | `; List audited OAM offsets in ascending order. These examples are not reservations.` | Pide offsets auditados en orden ascendente. |
| 170 | `; !DyxenOamLastFrame = $xxxxxx` | Ejemplo del byte que guarda el frame. |
| 171 | `; !DyxenOamCursor = $xxxxxx` | Ejemplo del byte que guarda el cursor. |
| 172 | `; !DyxenOamSlots = "$90,$98,$FC"` | Ejemplo de la lista de offsets. |
| 173 | `if not(defined("DyxenOamLastFrame")) \|\| not(defined("DyxenOamCursor")) \|\| not(defined("DyxenOamSlots"))` | Comprueba que existen los tres defines. |
| 174 | `error "Configure the Dyxen frame byte, cursor and slot list in DyxenOam200.asm."` | Falla el ensamblado si falta configuración. |
| 175 | `endif` | Cierra la comprobación. |
| 176 | `assert !DyxenOamLastFrame != !DyxenOamCursor, "Use two distinct FreeRAM bytes for Dyxen OAM."` | Exige dos direcciones distintas. |
| 178 | `; C set on entry: reset from sprite Start. C clear: claim an OAM slot.` | Describe los dos modos de entrada mediante Carry. |
| 179 | `; On claim, C = success and Y = OAM offset. Preserves X and tile scratch.` | Describe los resultados y el estado preservado. |
| 180 | `?main:` | Entrada de la rutina. |
| 181 | `BCC ?.Claim` | Con Carry limpio entra a reservar. |
| 182 | `LDA $13` | Para reiniciar, lee el frame actual. |
| 183 | `JSR ?.Reset` | Reinicia frame y cursor. |
| 184 | `RTL` | Retorna al sprite después del reinicio. |
| 186 | `?.Claim` | Entrada del modo de reserva. |
| 187 | `PHX` | Preserva el slot del sprite. |
| 189 | `LDA $13` | Lee el frame actual. |
| 190 | `CMP.l !DyxenOamLastFrame` | Lo compara con el último guardado. |
| 191 | `BEQ +` | Si coincide conserva el cursor. |
| 192 | `JSR ?.Reset` | Si cambió, lo reinicia. |
| 193 | `+` | Continúa con el cursor listo. |
| 194 | `LDA.l !DyxenOamCursor` | Lee el cursor. |
| 195 | `CMP.b #(?SlotsEnd-?Slots)` | Compara con el largo de la tabla. |
| 196 | `BCC +` | Si está dentro, se conserva. |
| 197 | `LDA.b #(?SlotsEnd-?Slots)` | Si quedó fuera, se limita al final. |
| 198 | `+` | Continúa con el índice válido. |
| 199 | `PHA                         ; Exclusive limit for the fallback scan.` | Apila el límite para un posible segundo tramo. |
| 200 | `TAX` | X pasa a ser el índice inicial. |
| 201 | `LDA.b #(?SlotsEnd-?Slots)` | A recibe el límite exclusivo del primer tramo. |
| 202 | `JSR ?.Scan` | Busca desde el cursor hasta el final. |
| 203 | `BCS ?.Found` | Si hay resultado, toma la salida común. |
| 205 | `PLA` | Recupera el límite guardado. |
| 206 | `BEQ ?.Full` | Si era cero, no queda ningún tramo anterior por buscar. |
| 207 | `PHA` | Conserva el límite en pila para la salida común. |
| 208 | `LDX #$00` | Empieza el reintento desde cero. |
| 209 | `JSR ?.Scan` | Busca hasta el índice inicial original. |
| 210 | `BCC ?.DiscardLimit` | Si el segundo tramo falla, descarta el límite. |
| 212 | `?.Found` | Salida exitosa. |
| 213 | `PLA` | Descarta el límite guardado. |
| 214 | `PLX` | Restaura el slot X. |
| 215 | `SEC` | Indica éxito en Carry. |
| 216 | `RTL` | Retorna con el offset en Y. |
| 218 | `?.DiscardLimit` | Salida para limpiar el límite pendiente. |
| 219 | `PLA` | Descarta el límite. |
| 220 | `?.Full` | Salida sin slot. |
| 221 | `PLX` | Restaura X. |
| 222 | `CLC` | Indica fallo en Carry. |
| 223 | `RTL` | Retorna al dibujador. |
| 225 | `?.Scan` | Entrada de la búsqueda de un tramo. |
| 226 | `PHA` | Apila su límite exclusivo. |
| 227 | `?.Next` | Inicio de la siguiente comprobación. |
| 228 | `TXA` | Copia el índice de X a A. |
| 229 | `CMP $01,s` | Compara contra el límite del tramo en el tope de la pila. |
| 230 | `BCS ?.Exhausted` | Si alcanza el límite, sale sin slot. |
| 231 | `LDA.l ?Slots,x` | Carga el offset OAM de la tabla. |
| 232 | `TAY` | Guarda el offset en Y. |
| 233 | `PHX` | Preserva el índice de tabla. |
| 234 | `TYX` | X pasa a indexar el OAM real. |
| 235 | `LDA.l $000201\|!addr,x` | Lee la Y de esa entrada. $0201 es la Y del primer slot. |
| 236 | `CMP #$F0` | Compara la Y con $F0. Z contiene el resultado correcto aquí. |
| 237 | `PLX` | **PLX modifica Z al recuperar el índice de tabla.** |
| 238 | `BEQ ?.Free` | **Fallo:** decide si el índice restaurado es cero. La decisión debería depender de que la Y leída sea $F0. |
| 239 | `INX` | Pasa al siguiente índice si no tomó el salto. |
| 240 | `BRA ?.Next` | Continúa la búsqueda. |
| 242 | `?.Free` | Bloque de slot considerado libre. |
| 243 | `INX` | Calcula el índice siguiente. |
| 244 | `TXA` | Pasa el índice a A. |
| 245 | `STA.l !DyxenOamCursor` | Actualiza el cursor. |
| 246 | `PLA` | Descarta el límite de este tramo. |
| 247 | `SEC` | Indica éxito. |
| 248 | `RTS` | Retorna de la búsqueda. |
| 250 | `?.Exhausted` | Salida al agotar el tramo. |
| 251 | `PLA` | Descarta su límite. |
| 252 | `CLC` | Indica fallo. |
| 253 | `RTS` | Retorna de la búsqueda. |
| 255 | `?.Reset` | Entrada del reinicio. |
| 256 | `STA.l !DyxenOamLastFrame` | Guarda el frame recibido en A. |
| 257 | `LDA #$00` | Prepara el índice inicial cero. |
| 258 | `STA.l !DyxenOamCursor` | Escribe el cursor compartido. |
| 259 | `RTS` | Retorna a quien pidió reiniciar. |
| 261 | `?Slots:` | Inicio de la tabla. |
| 262 | `db !DyxenOamSlots` | Emite los offsets configurados. |
| 263 | `?SlotsEnd:` | Etiqueta de fin. |
| 264 | `assert (?SlotsEnd-?Slots) >= 1 && (?SlotsEnd-?Slots) <= 64, "Configure 1 to 64 OAM slots."` | Comprueba en Asar que la tabla tenga entre 1 y 64 entradas. |
