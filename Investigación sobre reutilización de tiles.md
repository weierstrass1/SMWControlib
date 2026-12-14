# Reutilización de tiles en Dyxen

## El antecedente más cercano

En 2026 Lucas Merabet publicó **Chopper 2.0**, una reconstrucción del proceso de corte de Aladdin para Mega Drive. Evaluó 1.409 frames. Su modo de animación alinea frames vecinos, cuenta en cuántos aparece cada patrón de 8×8 y selecciona los presentes en más de cinco. Primero cubre los repetidos con A*, los enmascara y luego resuelve el resto. El umbral de cinco fue una elección experimental. [Método y resultados, fase 3](https://medium.com/coding-nexus/every-tile-counts-751bfcd3a0d8)

Frente al juego original, el autor reportó un **1,4 % menos de espacio en la base gráfica** en modo animación. Al optimizar cada frame por separado consiguió un 12,6 % menos de bloques de dibujo por frame y la base creció un 0,1 %. Son métricas distintas. El estudio parte de un juego que ya reutilizaba gráficos y deja abierta la cuestión del tiempo en Dyxen. [Resultados de Chopper 2.0](https://medium.com/coding-nexus/every-tile-counts-751bfcd3a0d8)

## Otras herramientas

| Herramienta | Qué aporta |
|---|---|
| [Tilificator](https://sourceforge.net/p/tilificator/wiki/Home/) | Optimiza el corte en sprites de hardware. Su autor muestra cómo el solapamiento permite mover los cortes en [un ejemplo de Mega Man](https://forums.nesdev.org/viewtopic.php?p=119506). No pude verificar el código de su buscador global. |
| [SGDK ResComp](https://github.com/Stephane-D/SGDK/blob/master/bin/rescomp.txt) | Permite priorizar tiles, entradas de dibujo o un equilibrio. Documenta que sus modos genéticos cuestan aproximadamente 25 y 150 veces el modo rápido. Su opción de duplicados trata frames consecutivos completos. |

## Cómo aprovecharlo en Dyxen

Hoy [ResolveGraphics](backend/Logic/SpriteResourceExport.Sections.cs#L24) identifica gráficos dinámicos por sus bytes y estáticos por banco, código y tamaño. Cuando llega ahí, el ripper ya eligió los cortes. Si una cabeza se desplazó tres píxeles y el corte incluye parte del cuerpo, sus bytes cambian. **La oportunidad está en elegir el mismo recorte de la cabeza antes de cerrar la cobertura.**

1. Recorrer las ventanas de 8×8 con paso de un píxel, incluyendo los bordes con transparencia. Ignorar ventanas vacías. Empaquetar cada fila de ocho índices de 4 bits en 32 bits. Para H se invierte el orden de los ocho índices y para V el de las filas. Elegir una orientación canónica y conservar el flip que reconstruye cada aparición. Confirmar coincidencias por contenido exacto.
2. Construir cada 16×16 con cuatro identificadores de 8×8 y sus orientaciones. Al aplicar H se intercambian izquierda y derecha y se invierten sus flips horizontales. Aplicar la misma regla en vertical. La SNES voltea el objeto completo. [Formato de sprites](https://snes.nesdev.org/wiki/Sprites)
3. Contar por separado las poses distintas y las apariciones aprovechables dentro de cada pose. Una zona plana puede generar cientos de ventanas solapadas. Contar solo las que aportan cobertura en la solución elegida. Para limitar RAM, una primera pasada cuenta patrones y una segunda recupera posiciones por pose.
4. Probar la cobertura con cortes compartidos y conservar la cobertura habitual como referencia dentro del mismo límite de tiempo. Comparar bytes empaquetados y entradas de dibujo. Fijar primero todas las repeticiones puede fragmentar el sobrante. Esta estrategia es heurística.

**Ejemplo.** Dos botas de 16×16 en espejo pueden ocupar 128 bytes y dos entradas de dibujo en una pose, frente a 256 bytes con gráficos separados. Si una bota reaparece en diez poses, cada pose conserva su entrada. El ahorro entre poses depende del empaquetado y de si el separador logra compartirla. No se deben contabilizar diez ahorros de VRAM simultánea.

## Qué medir antes de decidir sobre GPU

Compararía en Klobber y EyeRock el ripper actual, la deduplicación con flips después del corte y la detección previa. Verificaría píxel a píxel las poses reconstruidas y mediría tiempo de indexación, tiempo total, RAM máxima, entradas OAM, bytes por pose y tamaño del .bin con y sin separación. Así se puede aislar cuánto aporta cambiar los cortes. No encontré una medición comparable de CPU y GPU para este problema concreto.
