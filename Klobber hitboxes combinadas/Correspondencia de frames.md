# Correspondencia de frames de DKC2Klobber

Los índices parten en 0, igual que .Pose0 en Hitman. La columna Cabeza también es el índice de la pose del sprite completo. Cada otra columna indica qué pose de ese barril aporta sus hitboxes.

Verifiqué el .aseprite adjunto contra el maestro y comparé las máscaras de sus capas con las hojas de cada sección. Para las 156 poses combinadas, también comprobé que las definiciones coinciden con el barril original y con la cabeza desplazada. Si varias poses del barril coinciden con la imagen y las mismas hitboxes, aparecen juntas en la tabla.

| Cabeza | Normal | Verde | Calavera | Metal | Oil | TNT |
|---:|---:|---:|---:|---:|---:|---:|
| 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 1 | 0 | 0 | 0 | 0 | 0 | 0 |
| 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 3 | 0 | 0 | 0 | 0 | 0 | 0 |
| 4 | 0 | 0 | 0 | 0 | 0 | 0 |
| 5 | 0 | 0 | 0 | 0 | 0 | 0 |
| 6 | 0 | 0 | 0 | 0 | 0 | 0 |
| 7 | 0 | 0 | 0 | 0 | 0 | 0 |
| 8 | 0 | 0 | 0 | 0 | 0 | 0 |
| 9 | 1 | 1 | 1 | 1 | 1 | 1 |
| 10 | 2 | 2 | 2 | 2 | 2 | 2 |
| 11 | 3 | 3 | 3 | 3 | 3 | 3 |
| 12 | 4 | 4 | 4 | 4 | 4 | 4 |
| 13 | 5 | 5 | 5 | 5 | 5 | 5 |
| 14 | 6 | 6 | 6 | 6 | 6 | 6 |
| 15 | 7 | 7 | 7 | 7 | 7 | 7 |
| 16 | 8 | 8 | 8 | 8 | 8 | 8 |
| 17 | 9 | 9 | 9 | 9 | 9 | 9 |
| 18 | 10 | 10 | 10 | 10 | 10 | 10 |
| 19 | 11 | 11 | 11 | 11 | 11 | 11 |
| 20 | 12 | 12 | 5 | 12 | 5 | 12 |
| 21 | 13 | 13 | 12 | 13 | 12 | 13 |
| 22 | 14 | 14 | 13 | 14 | 13 | 14 |
| 23 | 15 | 15 | 14 | 15 | 14 | 15 |
| 24 | 16 | 16 | 15 | 15 | 15 | 16 |
| 25 | 17 | 17 | 16 | 16 | 16 | 17 |

El desplazamiento vertical de la cabeza es +3 px para Normal, Verde y TNT, +6 px para Metal y 0 para Calavera y Oil. X es 0 en todas. La pose 25 de la cabeza está vacía y la pose 17 del barril TNT también. Por eso la pose 25 combinada de TNT está vacía.
