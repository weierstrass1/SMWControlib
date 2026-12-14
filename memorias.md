# Memorias de Dyxen y Klobber

Archivo de contexto al 7 de diciembre de 2026. Resume las decisiones y pendientes de la conversación. Los documentos técnicos y los archivos de trabajo siguen en sus ubicaciones.

## Preferencias de trabajo

- Responder en español y mantener el chat breve. Entregar propuestas en Markdown con código real, antes y después, y ejemplos concretos. Esperar una solicitud de implementación antes de cambiar el código propuesto.
- Aplicar KISS y partir del código existente. Preferir correcciones pequeñas que resuelvan la causa. Las pruebas existentes no se editan para acomodar el resultado.
- En ASM, respetar los patrones del proyecto y los contratos reales de Dynamic Xtreme, Hitman y PIXI. Confirmar el ancho de registros, la pila y los bytes de scratch. Cuando la solicitud se limita al JSON, mantener el ASM fuera del cambio.

## Dyxen

- Herramienta .NET 10 para preparar sprites de SMW. El formato de proyecto es `.dyx`, con gráficos dinámicos por pose. Se retiraron el editor experimental y sus dependencias de Asar y Scintilla.
- El extractor genera datos de Dynamic Xtreme, Hitman y PIXI según las opciones del proyecto. `Load From Sprite` importa DrawInfo y DynamicInfo, con HitboxInfo opcional. Si el HitboxInfo tiene poses incompatibles, se avisa y se conservan los gráficos importables. También se importan las opciones de PIXI y las propiedades de Hitman cuando están presentes. Se verificó la conservación de propiedades de DKCKlump en el proyecto y el extractor.
- El pivote del editor usa el origen de la celda como referencia. El valor por defecto para un proyecto vacío es 8,8. En la vista de animación se corrigió un desplazamiento adicional de 8 píxeles y la liberación indebida del bitmap en caché. La revisión visual con Klobber quedó pendiente.
- Las tablas de animación exportadas se agrupan por nombre e índice en `NextPoses`, `Poses`, `Times` y `Flips` cuando hay flips. `AnimationStarts` genera offsets de 16 bits con expresiones como `dw NextPoses_Open_0-NextPoses`. Se verificaron las tablas y sus offsets con Asar.
- Se corrigió el exportador de JSON de PIXI en `controls/LogicControls/PixiExportEditor.cs`. Los nombres que contienen `/` se separaban como si fueran rutas y terminaban como `kick shell` y `bounce blk.`. Ahora se emiten `Hop in/kick shell` e `Invincible to star/cape/fire/bounce blk.`. Al cargar JSON antiguos, se recuperan los valores abreviados y prevalece el nombre completo cuando ambos están presentes. Se probó la importación y reexportación de los tres casos y se compiló Release.

## Sprite Ripper

- El modo elegido busca primero una cobertura especializada de 16×16 y luego intenta sustituir cada tile por uno, dos o tres de 8×8. Solo considera los píxeles que quedarían descubiertos al quitarlo y actualiza la cobertura tras cada sustitución. El mínimo de grandes puede demostrarse. La compactación es heurística.
- El formulario conserva el tiempo máximo de búsqueda por pose y el peso de la heurística. El peso cambia el orden de exploración. Los 8×8 ya no tienen cupo configurable. Stop deja la pose pendiente para reintentar. Cancel descarta el lote. Si expira la búsqueda, se compacta una cobertura completa disponible. La compactación se ejecuta después del plazo de búsqueda.
- Se retiraron de la aplicación A* mixto, CP-SAT y Corner Greedy. Se conservó el código del usuario en `GeometryChecker`. CP-SAT, el A* con caché por píxel y la aceleración inicial por GPU tuvieron regresiones. En EyeRock 3, el mayor costo medido estaba en recalcular el caché de los hijos en CPU.
- EyeRock usa celdas de 208×208 y el PNG de referencia tiene 199 poses. En el índice 29, la búsqueda especializada demostró 21 tiles grandes. La compactación sin cupo dio 16 grandes y 14 pequeños, 2.496 bytes. Los frames 77 y 78 del formulario corresponden a los índices 76 y 77. Ambos agotaron una prueba de 3 segundos aun con solo 16×16. El siguiente experimento discutido fue mejorar la cobertura inicial antes de intentar certificar el mínimo. No se implementó.
- El export `NewSM64Eyerock.dynamicinfo` declara 204 poses y suma 423.104 bytes transferidos, frente a 448.000 bytes en las 199 poses del anterior. La diferencia total es −5,6 %. Los índices compartidos no se verificaron como correspondencias visuales.

## Merge de Klobber

- Los exports originales están en `D:/hp/Escritorio/DyzenProject/DKC2Klobber`. Los offsets de referencia están en `C:/Users/HP/Documents/Codex/2026-12-04/tengo-este-x20/outputs/Klobber-maestro/offsets.json`.
- `Klobber hitboxes combinadas/` contiene seis `.hitboxinfo` de 26 poses y `Correspondencia de frames.md`. Se verificaron las 156 poses contra el maestro, las hojas fuente y las definiciones originales. El barril conserva su hitbox y solo se traslada la cabeza. El offset vertical es +3 px en Normal, Verde y TNT, +6 px en Metal y 0 en Calavera y Oil. Los índices de la tabla parten de 0.
- El paquete `Klobber Merge.zip` reúne entrada PIXI, recursos de Dynamic Xtreme y Hitman. Cabeza y pies comparten paleta. El barril activo usa un hash y una paleta propios. La versión indexa las bases de `DynamicPoseID`, `PoseID` y `HitboxContext`, y la pose maestra determina los offsets. Las cinco variables extra son `FrontFootLastPoseHashIndex`, `BackFootLastPoseHashIndex`, `BarrelLastPoseHashIndex`, `BarrelLastVersion` y `BarrelPalette`.
- El nibble bajo de ExtraByte1 selecciona Normal, Verde, Calavera, Metal, Oil y TNT en ese orden, de 0 a 5. La versión 6 es la variante de muerte con barril normal. Se comprobaron los bytes gráficos reempacados y la sintaxis de las ramas SA-1 y LoROM con Asar en un entorno de prueba. La integración completa en ROM no quedó verificada.
- En `SMWRR-First-Blood-SA1/Pixi/sprites/DKC2Klobber` se corrigieron solo los dos nombres del JSON. PIXI pasó a leerlo. Los cambios incidentales al ASM se revirtieron. La prueba de inserción en copia encontró errores posteriores de ensamblado y contextos de Hitman, independientes del JSON.
- En `SpritesWIP` se documentó una posible causa del espacio gráfico incorrecto al volver a pantalla. Klobber conserva el hash de la cabeza y el índice de la última pose fuera del área de render, y podría reutilizar un slot reasignado por Dynamic Xtreme. Fue una observación del ASM, sin confirmación en emulador ni cambios al proyecto. El diagnóstico quedó cerrado por el usuario. Véase `Diagnóstico del hash gráfico de Klobber.md` si solicita retomarlo.
